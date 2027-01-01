using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Authentication.Register;
using ApointMed.Api.Infrastructure.Authentication;

namespace ApointMed.Api.Features.Authentication.Web;

public sealed class WebRegisterEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/web/register", static async (
                HttpContext context,
                RegisterRequest request,
                IRequestHandler<RegisterRequest, Result<AuthResponse>> handler,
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
                return Results.Created("/api/auth/me", result.Value with
                {
                    RefreshToken = null,
                    RefreshTokenExpiresAtUtc = null,
                });
            })
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitingPolicies.Authentication)
            .WithName("WebRegister")
            .WithTags("Authentication")
            .WithSummary("Register a patient from the browser with refresh cookies.")
            .Produces<AuthResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<RegisterRequest>>();
    }
}
