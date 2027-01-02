using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Administration.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.BookingPolicies.UpdateBookingPolicy;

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
