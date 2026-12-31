using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Bookings.Shared;
using ApointMed.Api.Infrastructure.Bookings;
using ApointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ApointMed.Api.Features.Bookings.GetBookingById;

public sealed class GetBookingByIdHandler
    : IRequestHandler<GetBookingByIdRequest, Result<BookingResponse>>
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;

    public GetBookingByIdHandler(
        AppDbContext db,
        ICurrentUser currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<BookingResponse>> HandleAsync(
        GetBookingByIdRequest request,
        CancellationToken cancellationToken)
    {
        var booking = await _db.Bookings
            .AsNoTracking()
            .Include(candidate => candidate.Customer)
            .Include(candidate => candidate.Doctor)
            .SingleOrDefaultAsync(candidate => candidate.Id == request.Id, cancellationToken);
        if (booking is null)
        {
            return Result<BookingResponse>.Failure(BookingErrors.BookingNotFound);
        }

        var access = BookingAccess.EnsureRead(_currentUser, booking);
        if (access.IsFailure)
        {
            return Result<BookingResponse>.Failure(access.Error);
        }

        var resources = await _db.BookingResources
            .AsNoTracking()
            .Where(resource => resource.BookingId == booking.Id)
            .ToListAsync(cancellationToken);
        return Result<BookingResponse>.Success(
            BookingResponseFactory.FromSnapshot(BookingSnapshotFactory.Create(booking, resources)));
    }
}
