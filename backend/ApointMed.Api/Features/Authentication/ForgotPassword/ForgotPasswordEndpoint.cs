using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;

namespace ApointMed.Api.Features.Authentication.ForgotPassword;

public sealed class ForgotPasswordEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/forgot-password", static async (
                ForgotPasswordRequest request,
                IRequestHandler<ForgotPasswordRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("ForgotPassword")
            .WithTags("Authentication")
            .WithSummary("Request a password reset email. The response never reveals whether an account exists.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ForgotPasswordRequest>>();
    }
}
