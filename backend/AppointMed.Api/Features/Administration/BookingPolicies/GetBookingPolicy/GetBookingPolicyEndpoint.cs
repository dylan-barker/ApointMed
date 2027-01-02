using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.BookingPolicies.GetBookingPolicy;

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
