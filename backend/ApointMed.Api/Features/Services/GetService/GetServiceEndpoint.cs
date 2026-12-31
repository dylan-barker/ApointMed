using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Services.Shared;

namespace ApointMed.Api.Features.Services.GetService;

public sealed class GetServiceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/services/{id:guid}", static async (
                Guid id,
                IRequestHandler<GetServiceRequest, Result<ServiceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetServiceRequest { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetService")
            .WithTags("Services")
            .WithSummary("Retrieve a service with its resource requirements and linked doctors.")
            .Produces<ServiceResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
