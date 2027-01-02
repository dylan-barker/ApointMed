using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Customers.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Customers.SearchCustomers;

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
