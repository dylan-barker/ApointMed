using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.ListBlockedPeriods;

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
