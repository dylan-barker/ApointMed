using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Domain.Entities;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AppointMed.Api.Features.Administration.BookingPolicies.GetBookingPolicy;

public sealed class GetBookingPolicyHandler
    : IRequestHandler<GetBookingPolicyRequest, Result<BookingPolicyResponse>>
{
    private readonly AppDbContext _db;

    public GetBookingPolicyHandler(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Result<BookingPolicyResponse>> HandleAsync(
        GetBookingPolicyRequest request,
        CancellationToken cancellationToken)
    {
        var policy = await _db.BookingPolicies
            .AsNoTracking()
            .SingleAsync(candidate => candidate.Id == BookingPolicy.SingletonId, cancellationToken);

        return Result<BookingPolicyResponse>.Success(
            AdministrationResponseFactory.ToResponse(policy));
    }
}
