using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Infrastructure.Bookings;

public static class BookingErrors
{
    public static Error SlotUnavailable => Error.Conflict(
        "slot_unavailable",
        "The requested appointment slot is no longer available.");

    public static Error PatientOverlap => Error.Conflict(
        "patient_booking_overlap",
        "The patient already has an overlapping active booking.");

    public static Error IdempotencyKeyReused => Error.Conflict(
        "idempotency_key_reused",
        "The idempotency key was already used for a different booking request.");

    public static Error InvalidIdempotencyKey => Error.Validation(
        ValidationErrorCodes.ValidationFailed,
        "One or more validation errors occurred.",
        new Dictionary<string, string[]>
        {
            ["idempotencyKey"] = ["An Idempotency-Key header of at most 128 characters is required."],
        });

    public static Error BookingNotFound => Error.NotFound(
        "booking_not_found",
        "Booking was not found.");

    public static Error CustomerNotFound => Error.NotFound(
        "customer_not_found",
        "Customer profile was not found.");

    public static Error CustomerInactive => Error.Conflict(
        "customer_inactive",
        "The customer profile is inactive.");

    public static Error DoctorNotFound => Error.NotFound(
        "doctor_not_found",
        "Doctor was not found.");

    public static Error DoctorInactive => Error.Conflict(
        "doctor_unavailable",
        "The doctor is not available for bookings.");

    public static Error ServiceNotFound => Error.NotFound(
        "service_not_found",
        "Service was not found.");

    public static Error ServiceInactive => Error.Conflict(
        "service_unavailable",
        "The service is not available for bookings.");

    public static Error ServiceNotOffered => Error.Validation(
        ValidationErrorCodes.ValidationFailed,
        "One or more validation errors occurred.",
        new Dictionary<string, string[]>
        {
            ["serviceId"] = ["The selected doctor does not offer this service."],
        });

    public static Error BookingNotReschedulable => Error.Conflict(
        "booking_not_reschedulable",
        "Only pending or confirmed bookings can be rescheduled.");

    public static Error BookingExpired => Error.Conflict(
        "booking_expired",
        "The pending booking has expired and can no longer be changed.");

    public static Error CancellationCutoffPassed => Error.Conflict(
        "cancellation_cutoff_passed",
        "The booking can no longer be cancelled by the patient before the appointment.");

    public static Error AppointmentNotStarted => Error.Conflict(
        "appointment_not_started",
        "The appointment has not started yet.");

    public static Error InvalidTransition(BookingStatus from, BookingStatus to) => Error.Conflict(
        "invalid_booking_transition",
        $"A booking cannot transition from {from} to {to}.");
}
