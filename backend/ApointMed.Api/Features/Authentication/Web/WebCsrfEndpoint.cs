using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Authentication;

namespace ApointMed.Api.Features.Authentication.Web;

public sealed record WebCsrfResponse(string CsrfToken);

public sealed class WebCsrfEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/auth/web/csrf", static (
                HttpContext context,
                IWebAuthCookies cookies) =>
            {
                if (cookies.ReadRefreshToken(context.Request) is null)
                {
                    return Result.Failure(WebAuthErrors.InvalidRefreshToken).ToHttpResult();
                }

                return Results.Ok(new WebCsrfResponse(
                    cookies.EnsureCsrfToken(context.Request, context.Response)));
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("WebCsrf")
            .WithTags("Authentication")
            .WithSummary("Read or create the CSRF token for the browser session.")
            .Produces<WebCsrfResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
