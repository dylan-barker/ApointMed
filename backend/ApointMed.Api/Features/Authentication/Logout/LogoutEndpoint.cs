using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;

namespace ApointMed.Api.Features.Authentication.Logout;

public sealed class LogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/logout", static async (
                LogoutRequest request,
                IRequestHandler<LogoutRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("Logout")
            .WithTags("Authentication")
            .WithSummary("Sign out by revoking the refresh token family.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<LogoutRequest>>();
    }
}
