using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.DeactivateBlockedPeriod;

public sealed class DeactivateBlockedPeriodEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/doctors/{doctorId:guid}/blocked-periods/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                IRequestHandler<DeactivateBlockedPeriodRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new DeactivateBlockedPeriodRequest { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("DeactivateBlockedPeriod")
            .WithTags("Availability")
            .WithSummary("Deactivate a doctor's blocked period.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
