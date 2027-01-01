using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Administration.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;

public sealed class UpdateBookingPolicyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/booking-policy", static async (
                UpdateBookingPolicyRequest request,
                IRequestHandler<UpdateBookingPolicyRequest, Result<BookingPolicyResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.BookingPoliciesManage))
            .WithName("UpdateBookingPolicy")
            .WithTags("Administration")
            .WithSummary("Update the clinic booking policy and record an audit entry.")
            .Produces<BookingPolicyResponse>()
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateBookingPolicyRequest>>();
    }
}
