using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Resources.Shared;

namespace AppointMed.Api.Features.Resources.Resources.GetResource;

public sealed class GetResourceEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resources/{id:guid}", static async (
                Guid id,
                IRequestHandler<GetResourceRequest, Result<ResourceResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetResourceRequest { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetResource")
            .WithTags("Resources")
            .WithSummary("Retrieve a bookable resource.")
            .Produces<ResourceResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
