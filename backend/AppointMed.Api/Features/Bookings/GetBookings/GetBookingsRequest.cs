using AppointMed.Api.Common.Pagination;
namespace AppointMed.Api.Features.Bookings.GetBookings;

public enum BookingListScope
{
    All,
    Upcoming,
    Past,
    History,
}

public sealed class GetBookingsRequest : PaginationParameters
{
    public BookingListScope? Scope { get; set; }

    public Guid? DoctorId { get; init; }

    public Guid? CustomerId { get; init; }

    public string? Status { get; init; }

    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }
}
