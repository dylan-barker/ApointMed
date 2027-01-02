using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.WorkingHours.DeactivateWorkingHours;

public sealed class DeactivateWorkingHoursEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/doctors/{doctorId:guid}/working-hours/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                IRequestHandler<DeactivateWorkingHoursRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new DeactivateWorkingHoursRequest { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("DeactivateWorkingHours")
            .WithTags("Availability")
            .WithSummary("Deactivate a doctor's working-hours period without stranding appointments.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
