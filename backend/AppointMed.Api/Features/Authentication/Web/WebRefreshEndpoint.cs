using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Authentication.RefreshToken;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.Web;

public sealed class WebRefreshEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/web/refresh", static async (
                HttpContext context,
                IRequestHandler<RefreshTokenRequest, Result<AuthResponse>> handler,
                IWebAuthCookies cookies,
                CancellationToken cancellationToken) =>
            {
                var refreshToken = cookies.ReadRefreshToken(context.Request);
                if (refreshToken is null)
                {
                    return Result<AuthResponse>.Failure(WebAuthErrors.InvalidRefreshToken).ToHttpResult();
                }

                if (!cookies.ValidateCsrf(context.Request))
                {
                    return Result<AuthResponse>.Failure(WebAuthErrors.Csrf).ToHttpResult();
                }

                var result = await handler.HandleAsync(
                    new RefreshTokenRequest { RefreshToken = refreshToken },
                    cancellationToken);
                if (!result.IsSuccess)
                {
                    if (result.Error.Type == ErrorType.Unauthorized)
                    {
                        cookies.ClearSessionCookies(context.Response);
                    }

                    return result.ToHttpResult();
                }

                cookies.RotateRefreshCookie(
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
            .WithName("WebRefreshToken")
            .WithTags("Authentication")
            .WithSummary("Rotate the refresh cookie and issue a new access token.")
            .Produces<AuthResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
