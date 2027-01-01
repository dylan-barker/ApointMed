using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Authentication.Login;
using ApointMed.Api.Infrastructure.Authentication;

namespace ApointMed.Api.Features.Authentication.Web;

public sealed class WebLoginEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/web/login", static async (
                HttpContext context,
                LoginRequest request,
                IRequestHandler<LoginRequest, Result<AuthResponse>> handler,
                IWebAuthCookies cookies,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                if (!result.IsSuccess)
                {
                    return result.ToHttpResult();
                }

                cookies.IssueSessionCookies(
                    context.Response,
                    result.Value.RefreshToken!,
                    result.Value.RefreshTokenExpiresAtUtc!.Value);
                return Results.Ok(result.Value with
                {
                    RefreshToken = null,
                    RefreshTokenExpiresAtUtc = null,
                });
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("WebLogin")
            .WithTags("Authentication")
            .WithSummary("Sign in from the browser and issue refresh cookies.")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<LoginRequest>>();
    }
}
