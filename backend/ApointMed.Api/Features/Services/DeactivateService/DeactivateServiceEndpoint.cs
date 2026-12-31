using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Services.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Services.DeactivateService;

public sealed class DeactivateServiceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/services/{id:guid}", static async (
                Guid id,
                IRequestHandler<DeactivateServiceRequest, Result<ServiceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new DeactivateServiceRequest { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ServicesManage))
            .WithName("DeactivateService")
            .WithTags("Services")
            .WithSummary("Deactivate a service without deleting its history.")
            .Produces<ServiceResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
