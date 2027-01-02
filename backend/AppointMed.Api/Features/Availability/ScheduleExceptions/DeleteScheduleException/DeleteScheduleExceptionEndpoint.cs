using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.DeleteScheduleException;

public sealed class DeleteScheduleExceptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/doctors/{doctorId:guid}/schedule-exceptions/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                IRequestHandler<DeleteScheduleExceptionRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new DeleteScheduleExceptionRequest { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("DeleteScheduleException")
            .WithTags("Availability")
            .WithSummary("Delete a one-off schedule exception when no existing appointments would be stranded.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }
}
