using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Administration.Reports.GetReport;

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
