using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.Web;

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
