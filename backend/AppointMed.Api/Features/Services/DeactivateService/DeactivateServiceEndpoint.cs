using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Services.DeactivateService;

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
