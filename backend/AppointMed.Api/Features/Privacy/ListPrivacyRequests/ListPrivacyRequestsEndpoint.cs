using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Privacy.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Privacy.ListPrivacyRequests;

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
