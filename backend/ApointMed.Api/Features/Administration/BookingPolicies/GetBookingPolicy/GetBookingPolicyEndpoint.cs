using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.BookingPolicies.GetBookingPolicy;

public sealed class GetBookingPolicyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/booking-policy", static async (
                [AsParameters] GetBookingPolicyRequest request,
                IRequestHandler<GetBookingPolicyRequest, Result<BookingPolicyResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.BookingPoliciesManage))
            .WithName("GetBookingPolicy")
            .WithTags("Administration")
            .WithSummary("Get the clinic booking policy.")
            .Produces<BookingPolicyResponse>();
    }
}
