using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Auditing;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;

public sealed class UpdateBookingPolicyHandler
    : IRequestHandler<UpdateBookingPolicyRequest, Result<BookingPolicyResponse>>
{
    private readonly AppDbContext _db;
    private readonly AuditTrail _auditTrail;

    public UpdateBookingPolicyHandler(AppDbContext db, AuditTrail auditTrail)
    {
        _db = db;
        _auditTrail = auditTrail;
    }

    public async Task<Result<BookingPolicyResponse>> HandleAsync(
        UpdateBookingPolicyRequest request,
        CancellationToken cancellationToken)
    {
        var policy = await _db.BookingPolicies
            .SingleAsync(candidate => candidate.Id == BookingPolicy.SingletonId, cancellationToken);

        var oldValues = new
        {
            clinicTimeZoneId = policy.ClinicTimeZoneId,
            pendingHoldHours = policy.PendingHoldHours,
            pendingExpiryBeforeAppointmentMinutes = policy.PendingExpiryBeforeAppointmentMinutes,
            patientCancellationCutoffHours = policy.PatientCancellationCutoffHours,
            minimumBookingNoticeMinutes = policy.MinimumBookingNoticeMinutes,
            bookingWindowDays = policy.BookingWindowDays,
            slotIntervalMinutes = policy.SlotIntervalMinutes,
        };

        policy.ClinicTimeZoneId = request.ClinicTimeZoneId.Trim();
        policy.PendingHoldHours = request.PendingHoldHours;
        policy.PendingExpiryBeforeAppointmentMinutes = request.PendingExpiryBeforeAppointmentMinutes;
        policy.PatientCancellationCutoffHours = request.PatientCancellationCutoffHours;
        policy.MinimumBookingNoticeMinutes = request.MinimumBookingNoticeMinutes;
        policy.BookingWindowDays = request.BookingWindowDays;
        policy.SlotIntervalMinutes = request.SlotIntervalMinutes;

        _auditTrail.Record(
            "booking_policy_updated",
            nameof(BookingPolicy),
            policy.Id.ToString(),
            oldValues,
            new
            {
                clinicTimeZoneId = policy.ClinicTimeZoneId,
                pendingHoldHours = policy.PendingHoldHours,
                pendingExpiryBeforeAppointmentMinutes = policy.PendingExpiryBeforeAppointmentMinutes,
                patientCancellationCutoffHours = policy.PatientCancellationCutoffHours,
                minimumBookingNoticeMinutes = policy.MinimumBookingNoticeMinutes,
                bookingWindowDays = policy.BookingWindowDays,
                slotIntervalMinutes = policy.SlotIntervalMinutes,
            });

        await _db.SaveChangesAsync(cancellationToken);

        return Result<BookingPolicyResponse>.Success(
            AdministrationResponseFactory.ToResponse(policy));
    }
}
