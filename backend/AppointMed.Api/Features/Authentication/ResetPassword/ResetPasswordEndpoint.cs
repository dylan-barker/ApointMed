using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;

namespace AppointMed.Api.Features.Authentication.ResetPassword;

public sealed class ResetPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/reset-password", static async (
                ResetPasswordRequest request,
                IRequestHandler<ResetPasswordRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("ResetPassword")
            .WithTags("Authentication")
            .WithSummary("Reset a password with a single-use, expiring reset token.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ResetPasswordRequest>>();
    }
}
