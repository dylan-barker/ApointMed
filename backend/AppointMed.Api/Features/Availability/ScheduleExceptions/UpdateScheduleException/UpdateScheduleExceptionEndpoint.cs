using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.UpdateScheduleException;

public sealed class UpdateScheduleExceptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/doctors/{doctorId:guid}/schedule-exceptions/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                UpdateScheduleExceptionRequest request,
                IRequestHandler<UpdateScheduleExceptionRequest, Result<ScheduleExceptionResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    request with { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("UpdateScheduleException")
            .WithTags("Availability")
            .WithSummary("Update a schedule exception when no existing appointments would be stranded.")
            .Produces<ScheduleExceptionResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateScheduleExceptionRequest>>();
    }
}
