using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Availability;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Bookings;

public sealed class BookingReservationService : IBookingReservationService
{
    public const string CreateEndpoint = "POST /api/bookings";
    private static readonly TimeSpan IdempotencyLifetime = TimeSpan.FromHours(24);

    private readonly AppDbContext _db;
    private readonly BookingTransactionRunner _transactions;
    private readonly BookingLocks _locks;
    private readonly IAvailabilityService _availabilityService;
    private readonly AuditTrail _auditTrail;
    private readonly TimeProvider _timeProvider;

    public BookingReservationService(
        AppDbContext db,
        BookingTransactionRunner transactions,
        BookingLocks locks,
        IAvailabilityService availabilityService,
        AuditTrail auditTrail,
        TimeProvider timeProvider)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _availabilityService = availabilityService;
        _auditTrail = auditTrail;
        _timeProvider = timeProvider;
    }

    public Task<Result<BookingSnapshot>> CreateAsync(
        CreateBookingReservation request,
        CancellationToken cancellationToken) =>
        _transactions.ExecuteAsync(
            token => CreateWithinTransactionAsync(request, token),
            cancellationToken);

    public Task<Result<BookingSnapshot>> RescheduleAsync(
        RescheduleBookingReservation request,
        CancellationToken cancellationToken) =>
        _transactions.ExecuteAsync(
            token => RescheduleWithinTransactionAsync(request, token),
            cancellationToken);

    private async Task<Result<BookingSnapshot>> CreateWithinTransactionAsync(
        CreateBookingReservation request,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var startUtc = NormalizeUtc(request.StartDateTimeUtc);
        var notes = NormalizeNotes(request.Notes);
        var requestHash = ComputeRequestHash(
            request.CustomerId,
            request.DoctorId,
            request.ServiceId,
            startUtc,
            notes);

        var replay = await TryReplayIdempotencyAsync(
            request.UserId,
            request.IdempotencyKey,
            requestHash,
            nowUtc,
            cancellationToken);
        if (replay is not null)
        {
            return replay;
        }

        if (!await _locks.LockCustomerAsync(request.CustomerId, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.CustomerNotFound);
        }

        if (!await _locks.LockDoctorAsync(request.DoctorId, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.DoctorNotFound);
        }

        replay = await TryReplayIdempotencyAsync(
            request.UserId,
            request.IdempotencyKey,
            requestHash,
            nowUtc,
            cancellationToken);
        if (replay is not null)
        {
            return replay;
        }

        var customer = await _db.Customers
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == request.CustomerId, cancellationToken);
        if (customer is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.CustomerNotFound);
        }

        if (!customer.IsActive)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.CustomerInactive);
        }

        var targetResult = await LoadReservationTargetAsync(
            request.DoctorId,
            request.ServiceId,
            cancellationToken);
        if (targetResult.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(targetResult.Error);
        }

        var target = targetResult.Value;
        var requiredTypeIds = target.Service.RequiredResourceTypes
            .Select(requirement => requirement.ResourceTypeId)
            .ToHashSet();
        var resourceIds = await GetActiveResourceIdsAsync(requiredTypeIds, cancellationToken);
        await _locks.LockResourcesAsync(resourceIds, cancellationToken);

        var resources = await LoadActiveResourcesAsync(
            resourceIds,
            requiredTypeIds,
            cancellationToken);
        var endUtc = startUtc.AddMinutes(target.Service.DurationMinutes);
        await ExpireClashingPendingAsync(
            request.CustomerId,
            request.DoctorId,
            resourceIds,
            startUtc,
            endUtc,
            excludeBookingId: null,
            nowUtc,
            cancellationToken);

        var slotResult = await GetAvailableSlotAsync(
            request.DoctorId,
            request.ServiceId,
            startUtc,
            excludeBookingId: null,
            cancellationToken);
        if (slotResult.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(slotResult.Error);
        }

        if (await HasPatientOverlapAsync(
                request.CustomerId,
                startUtc,
                endUtc,
                excludeBookingId: null,
                nowUtc,
                cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.PatientOverlap);
        }

        var doctorCapacityUnit = await ChooseDoctorCapacityUnitAsync(
            request.DoctorId,
            target.Doctor.Capacity,
            startUtc,
            endUtc,
            excludeBookingId: null,
            nowUtc,
            cancellationToken);
        if (doctorCapacityUnit is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.SlotUnavailable);
        }

        var resourceUnits = await ChooseResourceUnitsAsync(
            requiredTypeIds,
            resources,
            startUtc,
            endUtc,
            excludeBookingId: null,
            nowUtc,
            cancellationToken);
        if (resourceUnits is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.SlotUnavailable);
        }

        var policy = await GetPolicyAsync(cancellationToken);
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            DoctorId = request.DoctorId,
            ServiceId = request.ServiceId,
            StartDateTimeUtc = startUtc,
            EndDateTimeUtc = slotResult.Value.EndDateTimeUtc,
            Status = BookingStatus.Pending,
            Notes = notes,
            PriceAtBooking = target.Service.Price,
            DoctorCapacityUnit = doctorCapacityUnit.Value,
            PendingExpiresAtUtc = CalculatePendingExpiry(nowUtc, startUtc, policy),
        };

        var bookingResources = BuildBookingResources(booking, resourceUnits, startUtc, endUtc);
        _db.Bookings.Add(booking);
        _db.BookingResources.AddRange(bookingResources);
        _auditTrail.Record(
            "booking_created",
            nameof(Booking),
            booking.Id.ToString(),
            newValues: new
            {
                doctorId = booking.DoctorId,
                serviceId = booking.ServiceId,
                startDateTimeUtc = booking.StartDateTimeUtc,
                status = booking.Status.ToString(),
            });

        await _db.SaveChangesAsync(cancellationToken);
        var snapshot = BookingSnapshotFactory.Create(booking, bookingResources);
        _db.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId,
            Endpoint = CreateEndpoint,
            IdempotencyKey = request.IdempotencyKey,
            RequestHash = requestHash,
            ResponseStatusCode = StatusCodes.Status201Created,
            ResponseBody = BookingSnapshotJson.Serialize(snapshot),
            ExpiresAtUtc = nowUtc.Add(IdempotencyLifetime),
        });
        await _db.SaveChangesAsync(cancellationToken);

        return Result<BookingSnapshot>.Success(snapshot);
    }

    private async Task<Result<BookingSnapshot>> RescheduleWithinTransactionAsync(
        RescheduleBookingReservation request,
        CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var startUtc = NormalizeUtc(request.StartDateTimeUtc);
        var notes = NormalizeNotes(request.Notes);

        var customerId = await _db.Bookings
            .AsNoTracking()
            .Where(booking => booking.Id == request.BookingId)
            .Select(booking => (Guid?)booking.CustomerId)
            .SingleOrDefaultAsync(cancellationToken);
        if (customerId is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        if (!await _locks.LockCustomerAsync(customerId.Value, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        if (!await _locks.LockBookingAsync(request.BookingId, cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        var booking = await _db.Bookings
            .SingleOrDefaultAsync(candidate => candidate.Id == request.BookingId, cancellationToken);
        if (booking is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotFound);
        }

        if (booking.Status is not (BookingStatus.Pending or BookingStatus.Confirmed))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingNotReschedulable);
        }

        if (booking.Status == BookingStatus.Pending &&
            booking.PendingExpiresAtUtc is not null &&
            booking.PendingExpiresAtUtc <= nowUtc)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.BookingExpired);
        }

        foreach (var doctorId in new[] { booking.DoctorId, request.DoctorId }
                     .Distinct()
                     .OrderBy(id => id))
        {
            await _locks.LockDoctorAsync(doctorId, cancellationToken);
        }

        var targetResult = await LoadReservationTargetAsync(
            request.DoctorId,
            request.ServiceId,
            cancellationToken);
        if (targetResult.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(targetResult.Error);
        }

        var target = targetResult.Value;
        var oldResourceIds = await _db.BookingResources
            .AsNoTracking()
            .Where(resource => resource.BookingId == booking.Id)
            .Select(resource => resource.ResourceId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var requiredTypeIds = target.Service.RequiredResourceTypes
            .Select(requirement => requirement.ResourceTypeId)
            .ToHashSet();
        var requiredResourceIds = await GetActiveResourceIdsAsync(requiredTypeIds, cancellationToken);
        var resourceIdsToLock = oldResourceIds
            .Concat(requiredResourceIds)
            .Distinct()
            .OrderBy(id => id)
            .ToArray();
        await _locks.LockResourcesAsync(resourceIdsToLock, cancellationToken);

        var resources = await LoadActiveResourcesAsync(
            requiredResourceIds,
            requiredTypeIds,
            cancellationToken);
        var endUtc = startUtc.AddMinutes(target.Service.DurationMinutes);
        await ExpireClashingPendingAsync(
            booking.CustomerId,
            request.DoctorId,
            requiredResourceIds,
            startUtc,
            endUtc,
            booking.Id,
            nowUtc,
            cancellationToken);

        var slotResult = await GetAvailableSlotAsync(
            request.DoctorId,
            request.ServiceId,
            startUtc,
            booking.Id,
            cancellationToken);
        if (slotResult.IsFailure)
        {
            return Result<BookingSnapshot>.Failure(slotResult.Error);
        }

        if (await HasPatientOverlapAsync(
                booking.CustomerId,
                startUtc,
                endUtc,
                booking.Id,
                nowUtc,
                cancellationToken))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.PatientOverlap);
        }

        var doctorCapacityUnit = await ChooseDoctorCapacityUnitAsync(
            request.DoctorId,
            target.Doctor.Capacity,
            startUtc,
            endUtc,
            booking.Id,
            nowUtc,
            cancellationToken);
        if (doctorCapacityUnit is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.SlotUnavailable);
        }

        var resourceUnits = await ChooseResourceUnitsAsync(
            requiredTypeIds,
            resources,
            startUtc,
            endUtc,
            booking.Id,
            nowUtc,
            cancellationToken);
        if (resourceUnits is null)
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.SlotUnavailable);
        }

        var policy = await GetPolicyAsync(cancellationToken);
        var previousStatus = booking.Status;
        var previousStartUtc = booking.StartDateTimeUtc;
        var previousDoctorId = booking.DoctorId;
        var previousServiceId = booking.ServiceId;

        if (booking.Status == BookingStatus.Confirmed)
        {
            booking.TransitionTo(BookingStatus.Pending);
        }

        booking.DoctorId = request.DoctorId;
        booking.ServiceId = request.ServiceId;
        booking.StartDateTimeUtc = startUtc;
        booking.EndDateTimeUtc = slotResult.Value.EndDateTimeUtc;
        booking.Notes = notes;
        booking.PriceAtBooking = target.Service.Price;
        booking.DoctorCapacityUnit = doctorCapacityUnit.Value;
        booking.PendingExpiresAtUtc = CalculatePendingExpiry(nowUtc, startUtc, policy);

        await _db.BookingResources
            .Where(resource => resource.BookingId == booking.Id)
            .ExecuteDeleteAsync(cancellationToken);
        var bookingResources = BuildBookingResources(booking, resourceUnits, startUtc, endUtc);
        _db.BookingResources.AddRange(bookingResources);
        _auditTrail.Record(
            "booking_rescheduled",
            nameof(Booking),
            booking.Id.ToString(),
            oldValues: new
            {
                doctorId = previousDoctorId,
                serviceId = previousServiceId,
                startDateTimeUtc = previousStartUtc,
                status = previousStatus.ToString(),
            },
            newValues: new
            {
                doctorId = booking.DoctorId,
                serviceId = booking.ServiceId,
                startDateTimeUtc = booking.StartDateTimeUtc,
                status = booking.Status.ToString(),
            });

        await _db.SaveChangesAsync(cancellationToken);
        return Result<BookingSnapshot>.Success(BookingSnapshotFactory.Create(booking, bookingResources));
    }

    private async Task<Result<ReservationTarget>> LoadReservationTargetAsync(
        Guid doctorId,
        Guid serviceId,
        CancellationToken cancellationToken)
    {
        var doctor = await _db.Doctors
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == doctorId, cancellationToken);
        if (doctor is null)
        {
            return Result<ReservationTarget>.Failure(BookingErrors.DoctorNotFound);
        }

        if (!doctor.IsActive)
        {
            return Result<ReservationTarget>.Failure(BookingErrors.DoctorInactive);
        }

        var service = await _db.Services
            .AsNoTracking()
            .Include(candidate => candidate.RequiredResourceTypes)
            .SingleOrDefaultAsync(candidate => candidate.Id == serviceId, cancellationToken);
        if (service is null)
        {
            return Result<ReservationTarget>.Failure(BookingErrors.ServiceNotFound);
        }

        if (!service.IsActive)
        {
            return Result<ReservationTarget>.Failure(BookingErrors.ServiceInactive);
        }

        var offered = await _db.DoctorServices
            .AsNoTracking()
            .AnyAsync(
                link => link.DoctorId == doctorId && link.ServiceId == serviceId,
                cancellationToken);
        if (!offered)
        {
            return Result<ReservationTarget>.Failure(BookingErrors.ServiceNotOffered);
        }

        return Result<ReservationTarget>.Success(new ReservationTarget(doctor, service));
    }

    private async Task<Result<AvailabilitySlot>> GetAvailableSlotAsync(
        Guid doctorId,
        Guid serviceId,
        DateTime startUtc,
        Guid? excludeBookingId,
        CancellationToken cancellationToken)
    {
        var policy = await GetPolicyAsync(cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);
        var localDate = DateOnly.FromDateTime(AvailabilityCalculator.ToLocal(startUtc, timeZone));
        var scheduleResult = await _availabilityService.GetScheduleAsync(
            new AvailabilityQuery(
                doctorId,
                serviceId,
                localDate,
                localDate,
                excludeBookingId),
            cancellationToken);
        if (scheduleResult.IsFailure)
        {
            return Result<AvailabilitySlot>.Failure(scheduleResult.Error);
        }

        var day = scheduleResult.Value.Days.SingleOrDefault(candidate => candidate.Date == localDate);
        var slot = day?.Slots.SingleOrDefault(candidate => candidate.StartDateTimeUtc == startUtc);
        return slot is null
            ? Result<AvailabilitySlot>.Failure(BookingErrors.SlotUnavailable)
            : Result<AvailabilitySlot>.Success(slot);
    }

    private async Task<bool> HasPatientOverlapAsync(
        Guid customerId,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludeBookingId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var excludedId = excludeBookingId ?? Guid.Empty;
        return await _db.Bookings
            .AsNoTracking()
            .AnyAsync(
                booking =>
                    booking.CustomerId == customerId &&
                    booking.Id != excludedId &&
                    booking.StartDateTimeUtc < endUtc &&
                    booking.EndDateTimeUtc > startUtc &&
                    (booking.Status == BookingStatus.Confirmed ||
                     (booking.Status == BookingStatus.Pending &&
                      (booking.PendingExpiresAtUtc == null || booking.PendingExpiresAtUtc > nowUtc))),
                cancellationToken);
    }

    private async Task<int?> ChooseDoctorCapacityUnitAsync(
        Guid doctorId,
        int capacity,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludeBookingId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var excludedId = excludeBookingId ?? Guid.Empty;
        var occupiedUnits = await _db.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.DoctorId == doctorId &&
                booking.Id != excludedId &&
                booking.StartDateTimeUtc < endUtc &&
                booking.EndDateTimeUtc > startUtc &&
                (booking.Status == BookingStatus.Confirmed ||
                 (booking.Status == BookingStatus.Pending &&
                  (booking.PendingExpiresAtUtc == null || booking.PendingExpiresAtUtc > nowUtc))))
            .Select(booking => booking.DoctorCapacityUnit)
            .Distinct()
            .ToListAsync(cancellationToken);

        for (var unit = 1; unit <= capacity; unit++)
        {
            if (!occupiedUnits.Contains(unit))
            {
                return unit;
            }
        }

        return null;
    }

    private async Task<IReadOnlyList<ResourceCapacityUnit>?> ChooseResourceUnitsAsync(
        IReadOnlySet<Guid> requiredTypeIds,
        IReadOnlyList<ResourceSelection> resources,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludeBookingId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (requiredTypeIds.Count == 0)
        {
            return [];
        }

        var resourceIds = resources.Select(resource => resource.Id).ToArray();
        var excludedId = excludeBookingId ?? Guid.Empty;
        var reservations = await (
                from reservation in _db.BookingResources.AsNoTracking()
                join booking in _db.Bookings.AsNoTracking() on reservation.BookingId equals booking.Id
                where resourceIds.Contains(reservation.ResourceId) &&
                      booking.Id != excludedId &&
                      reservation.StartDateTimeUtc < endUtc &&
                      reservation.EndDateTimeUtc > startUtc &&
                      (booking.Status == BookingStatus.Confirmed ||
                       (booking.Status == BookingStatus.Pending &&
                        (booking.PendingExpiresAtUtc == null || booking.PendingExpiresAtUtc > nowUtc)))
                select new { reservation.ResourceId, reservation.CapacityUnit })
            .ToListAsync(cancellationToken);

        var chosen = new List<ResourceCapacityUnit>();
        foreach (var typeId in requiredTypeIds.OrderBy(id => id))
        {
            var typeResources = resources
                .Where(resource => resource.ResourceTypeId == typeId)
                .OrderBy(resource => resource.Id)
                .ToArray();
            if (typeResources.Length == 0)
            {
                return null;
            }

            var selected = false;
            foreach (var resource in typeResources)
            {
                var occupiedUnits = reservations
                    .Where(reservation => reservation.ResourceId == resource.Id)
                    .Select(reservation => reservation.CapacityUnit)
                    .ToHashSet();
                for (var unit = 1; unit <= resource.Capacity; unit++)
                {
                    if (occupiedUnits.Contains(unit))
                    {
                        continue;
                    }

                    chosen.Add(new ResourceCapacityUnit(resource.Id, unit));
                    selected = true;
                    break;
                }

                if (selected)
                {
                    break;
                }
            }

            if (!selected)
            {
                return null;
            }
        }

        return chosen;
    }

    private async Task ExpireClashingPendingAsync(
        Guid customerId,
        Guid doctorId,
        IReadOnlyCollection<Guid> resourceIds,
        DateTime startUtc,
        DateTime endUtc,
        Guid? excludeBookingId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var excludedId = excludeBookingId ?? Guid.Empty;
        var query = _db.Bookings.Where(booking =>
            booking.Status == BookingStatus.Pending &&
            booking.PendingExpiresAtUtc != null &&
            booking.PendingExpiresAtUtc <= nowUtc &&
            booking.Id != excludedId &&
            booking.StartDateTimeUtc < endUtc &&
            booking.EndDateTimeUtc > startUtc);

        var resourceIdList = resourceIds.ToList();
        query = resourceIdList.Count == 0
            ? query.Where(booking =>
                booking.CustomerId == customerId || booking.DoctorId == doctorId)
            : query.Where(booking =>
                booking.CustomerId == customerId ||
                booking.DoctorId == doctorId ||
                booking.Resources.Any(resource => resourceIdList.Contains(resource.ResourceId)));

        var pendingBookings = await query.ToListAsync(cancellationToken);
        if (pendingBookings.Count == 0)
        {
            return;
        }

        var pendingIds = pendingBookings.Select(booking => booking.Id).ToArray();
        await _db.BookingResources
            .Where(resource => pendingIds.Contains(resource.BookingId))
            .ExecuteDeleteAsync(cancellationToken);

        foreach (var pending in pendingBookings)
        {
            pending.TransitionTo(BookingStatus.Cancelled, CancellationReason.Expired, nowUtc);
            pending.PendingExpiresAtUtc = null;
            _auditTrail.Record(
                "booking_expired",
                nameof(Booking),
                pending.Id.ToString(),
                newValues: new { status = pending.Status.ToString(), cancellationReason = "Expired" });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task<List<Guid>> GetActiveResourceIdsAsync(
        IReadOnlySet<Guid> requiredTypeIds,
        CancellationToken cancellationToken) =>
        requiredTypeIds.Count == 0
            ? []
            : await _db.Resources
                .AsNoTracking()
                .Where(resource =>
                    resource.IsActive &&
                    resource.ResourceType!.IsActive &&
                    requiredTypeIds.Contains(resource.ResourceTypeId))
                .OrderBy(resource => resource.Id)
                .Select(resource => resource.Id)
                .ToListAsync(cancellationToken);

    private async Task<List<ResourceSelection>> LoadActiveResourcesAsync(
        IReadOnlyCollection<Guid> resourceIds,
        IReadOnlySet<Guid> requiredTypeIds,
        CancellationToken cancellationToken) =>
        resourceIds.Count == 0
            ? []
            : await _db.Resources
                .AsNoTracking()
                .Where(resource =>
                    resourceIds.Contains(resource.Id) &&
                    resource.IsActive &&
                    resource.ResourceType!.IsActive &&
                    requiredTypeIds.Contains(resource.ResourceTypeId))
                .OrderBy(resource => resource.Id)
                .Select(resource => new ResourceSelection(
                    resource.Id,
                    resource.ResourceTypeId,
                    resource.Capacity))
                .ToListAsync(cancellationToken);

    private async Task<BookingPolicy> GetPolicyAsync(CancellationToken cancellationToken) =>
        await _db.BookingPolicies
            .AsNoTracking()
            .SingleAsync(policy => policy.Id == BookingPolicy.SingletonId, cancellationToken);

    private async Task<Result<BookingSnapshot>?> TryReplayIdempotencyAsync(
        Guid userId,
        string idempotencyKey,
        string requestHash,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var record = await _db.IdempotencyRecords
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.UserId == userId &&
                    candidate.Endpoint == CreateEndpoint &&
                    candidate.IdempotencyKey == idempotencyKey,
                cancellationToken);
        if (record is null)
        {
            return null;
        }

        if (record.ExpiresAtUtc <= nowUtc)
        {
            _db.IdempotencyRecords.Remove(record);
            await _db.SaveChangesAsync(cancellationToken);
            return null;
        }

        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            return Result<BookingSnapshot>.Failure(BookingErrors.IdempotencyKeyReused);
        }

        var snapshot = record.ResponseBody is null
            ? null
            : BookingSnapshotJson.Deserialize(record.ResponseBody);
        return snapshot is null
            ? Result<BookingSnapshot>.Failure(Error.Failure(
                "idempotency_response_invalid",
                "The stored idempotency response could not be read."))
            : Result<BookingSnapshot>.Success(snapshot);
    }

    private static List<BookingResource> BuildBookingResources(
        Booking booking,
        IReadOnlyList<ResourceCapacityUnit> resourceUnits,
        DateTime startUtc,
        DateTime endUtc) =>
        resourceUnits
            .Select(unit => new BookingResource
            {
                BookingId = booking.Id,
                ResourceId = unit.ResourceId,
                CapacityUnit = unit.CapacityUnit,
                StartDateTimeUtc = startUtc,
                EndDateTimeUtc = endUtc,
            })
            .ToList();

    private static DateTime CalculatePendingExpiry(
        DateTime nowUtc,
        DateTime startUtc,
        BookingPolicy policy)
    {
        var holdExpiry = nowUtc.AddHours(policy.PendingHoldHours);
        var appointmentExpiry = startUtc.AddMinutes(-policy.PendingExpiryBeforeAppointmentMinutes);
        return holdExpiry <= appointmentExpiry ? holdExpiry : appointmentExpiry;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };

    private static string? NormalizeNotes(string? notes) =>
        string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

    private static string ComputeRequestHash(
        Guid customerId,
        Guid doctorId,
        Guid serviceId,
        DateTime startUtc,
        string? notes)
    {
        var payload = JsonSerializer.Serialize(new
        {
            customerId,
            doctorId,
            serviceId,
            startDateTimeUtc = startUtc,
            notes,
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private sealed record ReservationTarget(Doctor Doctor, Service Service);

    private sealed record ResourceSelection(Guid Id, Guid ResourceTypeId, int Capacity);

    private sealed record ResourceCapacityUnit(Guid ResourceId, int CapacityUnit);
}
