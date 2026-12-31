using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.ScheduleExceptions.DeleteScheduleException;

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
