using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Authentication.Logout;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.Web;

public sealed class WebLogoutEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/web/logout", static async (
                HttpContext context,
                IRequestHandler<LogoutRequest, Result> handler,
                IWebAuthCookies cookies,
                CancellationToken cancellationToken) =>
            {
                if (!cookies.ValidateCsrf(context.Request))
                {
                    return Result.Failure(WebAuthErrors.Csrf).ToHttpResult();
                }

                var result = await handler.HandleAsync(
                    new LogoutRequest
                    {
                        RefreshToken = cookies.ReadRefreshToken(context.Request) ?? string.Empty,
                    },
                    cancellationToken);
                if (result.IsSuccess)
                {
                    cookies.ClearSessionCookies(context.Response);
                }

                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("WebLogout")
            .WithTags("Authentication")
            .WithSummary("Sign out of the browser session and clear refresh cookies.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
