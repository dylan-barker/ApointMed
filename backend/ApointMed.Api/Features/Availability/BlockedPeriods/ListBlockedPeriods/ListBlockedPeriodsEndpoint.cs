using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;

public sealed class ListBlockedPeriodsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/doctors/{doctorId:guid}/blocked-periods", static async (
                Guid doctorId,
                [AsParameters] ListBlockedPeriodsRequest request,
                IRequestHandler<ListBlockedPeriodsRequest, Result<IReadOnlyList<BlockedPeriodResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new ListBlockedPeriodsRequest
                    {
                        DoctorId = doctorId,
                        FromUtc = request.FromUtc,
                        ToUtc = request.ToUtc,
                        IsActive = request.IsActive,
                    },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("ListBlockedPeriods")
            .WithTags("Availability")
            .WithSummary("List a doctor's blocked periods.")
            .Produces<IReadOnlyList<BlockedPeriodResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListBlockedPeriodsRequest>>();
    }
}
