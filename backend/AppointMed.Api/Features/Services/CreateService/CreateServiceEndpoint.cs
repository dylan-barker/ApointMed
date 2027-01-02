using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Services.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Services.CreateService;

public sealed class CreateServiceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/services", static async (
                CreateServiceRequest request,
                IRequestHandler<CreateServiceRequest, Result<ServiceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/services/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ServicesManage))
            .WithName("CreateService")
            .WithTags("Services")
            .WithSummary("Create a service with duration, price, required resource types and linked doctors.")
            .Produces<ServiceResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateServiceRequest>>();
    }
}
