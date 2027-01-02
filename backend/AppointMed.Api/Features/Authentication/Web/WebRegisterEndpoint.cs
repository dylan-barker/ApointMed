using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Authentication.Register;
using AppointMed.Api.Infrastructure.Authentication;

namespace AppointMed.Api.Features.Authentication.Web;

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
