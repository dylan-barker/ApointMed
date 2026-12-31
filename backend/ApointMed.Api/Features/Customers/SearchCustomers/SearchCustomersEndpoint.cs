using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Customers.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Customers.SearchCustomers;

public sealed class SearchCustomersEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/customers", static async (
                [AsParameters] SearchCustomersRequest request,
                IRequestHandler<SearchCustomersRequest, Result<PagedResult<CustomerSummaryResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.CustomersRead))
            .WithName("SearchCustomers")
            .WithTags("Customers")
            .WithSummary("Search and page customer profiles.")
            .Produces<PagedResult<CustomerSummaryResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<SearchCustomersRequest>>();
    }
}
