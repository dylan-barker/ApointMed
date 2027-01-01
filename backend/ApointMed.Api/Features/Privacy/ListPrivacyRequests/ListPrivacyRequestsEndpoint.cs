using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Privacy.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Privacy.ListPrivacyRequests;

public sealed class ListPrivacyRequestsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/privacy-requests", static async (
                [AsParameters] ListPrivacyRequestsRequest request,
                IRequestHandler<ListPrivacyRequestsRequest, Result<PagedResult<AdminPrivacyRequestResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.PrivacyManage))
            .WithName("ListPrivacyRequests")
            .WithTags("Privacy")
            .WithSummary("Search and page personal-data requests.")
            .Produces<PagedResult<AdminPrivacyRequestResponse>>()
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListPrivacyRequestsRequest>>();
    }
}
