using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Privacy.Shared;

namespace AppointMed.Api.Features.Privacy.ListMyPrivacyRequests;

public sealed class ListMyPrivacyRequestsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/privacy/requests", static async (
                IRequestHandler<ListMyPrivacyRequestsRequest, Result<IReadOnlyList<PrivacyRequestResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new ListMyPrivacyRequestsRequest(), cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ListMyPrivacyRequests")
            .WithTags("Privacy")
            .WithSummary("List the signed-in user's personal-data requests.")
            .Produces<IReadOnlyList<PrivacyRequestResponse>>();
    }
}
