using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Privacy.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Privacy.ResolvePrivacyRequest;

public sealed class ResolvePrivacyRequestEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/admin/privacy-requests/{id:guid}", static async (
                Guid id,
                ResolvePrivacyRequestRequest request,
                IRequestHandler<ResolvePrivacyRequestRequest, Result<AdminPrivacyRequestResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.PrivacyManage))
            .WithName("ResolvePrivacyRequest")
            .WithTags("Privacy")
            .WithSummary("Mark an open personal-data request as completed or rejected.")
            .Produces<AdminPrivacyRequestResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ResolvePrivacyRequestRequest>>();
    }
}
