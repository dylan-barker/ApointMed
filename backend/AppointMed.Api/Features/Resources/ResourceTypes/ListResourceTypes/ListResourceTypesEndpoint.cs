using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Resources.Shared;

namespace AppointMed.Api.Features.Resources.ResourceTypes.ListResourceTypes;

public sealed class ListResourceTypesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/resource-types", static async (
                [AsParameters] ListResourceTypesRequest request,
                IRequestHandler<ListResourceTypesRequest, Result<PagedResult<ResourceTypeResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ListResourceTypes")
            .WithTags("ResourceTypes")
            .WithSummary("List and page resource types.")
            .Produces<PagedResult<ResourceTypeResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListResourceTypesRequest>>();
    }
}
