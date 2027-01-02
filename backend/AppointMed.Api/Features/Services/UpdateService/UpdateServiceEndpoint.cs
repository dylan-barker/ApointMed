using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Services.UpdateService;

public sealed class UpdateServiceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/services/{id:guid}", static async (
                Guid id,
                UpdateServiceRequest request,
                IRequestHandler<UpdateServiceRequest, Result<ServiceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ServicesManage))
            .WithName("UpdateService")
            .WithTags("Services")
            .WithSummary("Update a service's details, resource requirements and linked doctors.")
            .Produces<ServiceResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateServiceRequest>>();
    }
}
