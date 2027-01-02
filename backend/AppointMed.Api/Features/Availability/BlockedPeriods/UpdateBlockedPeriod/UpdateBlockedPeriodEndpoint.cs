using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;

public sealed class UpdateBlockedPeriodEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/doctors/{doctorId:guid}/blocked-periods/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                UpdateBlockedPeriodRequest request,
                IRequestHandler<UpdateBlockedPeriodRequest, Result<BlockedPeriodResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    request with { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("UpdateBlockedPeriod")
            .WithTags("Availability")
            .WithSummary("Update or deactivate a doctor's blocked period.")
            .Produces<BlockedPeriodResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateBlockedPeriodRequest>>();
    }
}
