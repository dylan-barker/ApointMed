using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Administration.Reports.GetReport;

public sealed class GetReportEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/reports", static async (
                [AsParameters] GetReportRequest request,
                IRequestHandler<GetReportRequest, Result<ReportResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.ReportsRead))
            .WithName("GetReports")
            .WithTags("Administration")
            .WithSummary("Get aggregate booking, cancellation, no-show and utilisation figures.")
            .Produces<ReportResponse>()
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<GetReportRequest>>();
    }
}
