using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Privacy.ResolvePrivacyRequest;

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
