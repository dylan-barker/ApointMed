using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Domain.Enums;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Infrastructure.Availability;

public sealed class AvailabilityService : IAvailabilityService
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public AvailabilityService(AppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public async Task<Result<AvailabilitySchedule>> GetScheduleAsync(
        AvailabilityQuery query,
        CancellationToken cancellationToken)
    {
        if (query.To < query.From ||
            query.To.DayNumber - query.From.DayNumber + 1 > AvailabilityLimits.MaxDateRangeDays)
        {
            return Result<AvailabilitySchedule>.Failure(
                AvailabilityValidationErrors.DateRange(AvailabilityLimits.MaxDateRangeDays));
        }

        var doctor = await _db.Doctors
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == query.DoctorId, cancellationToken);
        if (doctor is null || !doctor.IsActive)
        {
            return Result<AvailabilitySchedule>.Failure(
                Error.NotFound("doctor_not_found", "Doctor was not found."));
        }

        var service = await _db.Services
            .AsNoTracking()
            .Include(candidate => candidate.RequiredResourceTypes)
            .SingleOrDefaultAsync(candidate => candidate.Id == query.ServiceId, cancellationToken);
        if (service is null || !service.IsActive)
        {
            return Result<AvailabilitySchedule>.Failure(
                Error.NotFound("service_not_found", "Service was not found."));
        }

        var offersService = await _db.DoctorServices
            .AsNoTracking()
            .AnyAsync(
                link => link.DoctorId == doctor.Id && link.ServiceId == service.Id,
                cancellationToken);
        if (!offersService)
        {
            return Result<AvailabilitySchedule>.Failure(
                Error.Validation(
                    ValidationErrorCodes.ValidationFailed,
                    "One or more validation errors occurred.",
                    new Dictionary<string, string[]>
                    {
                        ["serviceId"] = ["The selected doctor does not offer this service."],
                    }));
        }

        var policy = await _db.BookingPolicies
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == BookingPolicy.SingletonId, cancellationToken);
        var timeZone = AvailabilityCalculator.ResolveTimeZone(policy.ClinicTimeZoneId);
        var (rangeStartUtc, rangeEndUtc) =
            AvailabilityCalculator.GetLocalDateRangeUtc(query.From, query.To, timeZone);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;

        var workingHours = await _db.WorkingHours
            .AsNoTracking()
            .Where(hours => hours.DoctorId == doctor.Id && hours.IsActive)
            .ToListAsync(cancellationToken);

        var scheduleExceptions = await _db.ScheduleExceptions
            .AsNoTracking()
            .Where(exception =>
                exception.DoctorId == doctor.Id &&
                exception.Date >= query.From &&
                exception.Date <= query.To)
            .ToListAsync(cancellationToken);

        var holidayDates = await _db.Holidays
            .AsNoTracking()
            .Where(holiday =>
                holiday.IsActive &&
                holiday.Date >= query.From &&
                holiday.Date <= query.To)
            .Select(holiday => holiday.Date)
            .ToListAsync(cancellationToken);

        var blockedPeriods = await _db.BlockedPeriods
            .AsNoTracking()
            .Where(period =>
                period.DoctorId == doctor.Id &&
                period.IsActive &&
                period.StartDateTimeUtc < rangeEndUtc &&
                period.EndDateTimeUtc > rangeStartUtc)
            .ToListAsync(cancellationToken);

        var doctorBookingsQuery = _db.Bookings
            .AsNoTracking()
            .Where(booking =>
                booking.DoctorId == doctor.Id &&
                (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed) &&
                booking.StartDateTimeUtc < rangeEndUtc &&
                booking.EndDateTimeUtc > rangeStartUtc);
        if (query.ExcludeBookingId is not null)
        {
            doctorBookingsQuery = doctorBookingsQuery.Where(
                booking => booking.Id != query.ExcludeBookingId.Value);
        }

        var doctorBookings = await doctorBookingsQuery
            .Select(booking => new DoctorBookingOccupancy(
                booking.Id,
                booking.DoctorCapacityUnit,
                booking.StartDateTimeUtc,
                booking.EndDateTimeUtc,
                booking.Status,
                booking.PendingExpiresAtUtc))
            .ToListAsync(cancellationToken);

        var requiredResourceTypeIds = service.RequiredResourceTypes
            .Select(requirement => requirement.ResourceTypeId)
            .ToHashSet();

        var resources = requiredResourceTypeIds.Count == 0
            ? []
            : await _db.Resources
                .AsNoTracking()
                .Where(resource =>
                    resource.IsActive &&
                    resource.ResourceType!.IsActive &&
                    requiredResourceTypeIds.Contains(resource.ResourceTypeId))
                .Select(resource => new AvailabilityResource(
                    resource.Id,
                    resource.ResourceTypeId,
                    resource.Capacity))
                .ToListAsync(cancellationToken);

        var resourceReservations = new List<ResourceOccupancy>();
        if (requiredResourceTypeIds.Count > 0)
        {
            var excludeBookingId = query.ExcludeBookingId;
            var resourceReservationsQuery =
                from reservation in _db.BookingResources.AsNoTracking()
                join booking in _db.Bookings.AsNoTracking() on reservation.BookingId equals booking.Id
                join resource in _db.Resources.AsNoTracking() on reservation.ResourceId equals resource.Id
                where requiredResourceTypeIds.Contains(resource.ResourceTypeId) &&
                      (booking.Status == BookingStatus.Pending || booking.Status == BookingStatus.Confirmed) &&
                      reservation.StartDateTimeUtc < rangeEndUtc &&
                      reservation.EndDateTimeUtc > rangeStartUtc &&
                      booking.StartDateTimeUtc < rangeEndUtc &&
                      booking.EndDateTimeUtc > rangeStartUtc &&
                      (excludeBookingId == null || booking.Id != excludeBookingId.Value)
                select new ResourceOccupancy(
                    booking.Id,
                    reservation.ResourceId,
                    reservation.CapacityUnit,
                    reservation.StartDateTimeUtc,
                    reservation.EndDateTimeUtc,
                    booking.Status,
                    booking.PendingExpiresAtUtc);

            resourceReservations = await resourceReservationsQuery.ToListAsync(cancellationToken);
        }

        var input = new AvailabilityInput(
            doctor.Id,
            doctor.Capacity,
            service.DurationMinutes,
            requiredResourceTypeIds,
            query.From,
            query.To,
            nowUtc,
            policy,
            workingHours,
            scheduleExceptions,
            holidayDates.ToHashSet(),
            blockedPeriods,
            doctorBookings,
            resourceReservations,
            resources);

        return Result<AvailabilitySchedule>.Success(AvailabilityCalculator.Calculate(input));
    }
}

public static class AvailabilityValidationErrors
{
    public static Error DateRange(int maxDays) =>
        Error.Validation(
            ValidationErrorCodes.ValidationFailed,
            "One or more validation errors occurred.",
            new Dictionary<string, string[]>
            {
                ["dateRange"] = [$"The date range must be between 1 and {maxDays} days, with the end date on or after the start date."],
            });
}
