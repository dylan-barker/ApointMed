using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.CreateScheduleException;

public sealed class CreateScheduleExceptionEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/doctors/{doctorId:guid}/schedule-exceptions", static async (
                Guid doctorId,
                CreateScheduleExceptionRequest request,
                IRequestHandler<CreateScheduleExceptionRequest, Result<ScheduleExceptionResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { DoctorId = doctorId }, cancellationToken);
                return result.IsSuccess
                    ? Results.Created(
                        $"/api/doctors/{doctorId}/schedule-exceptions/{result.Value.Id}",
                        result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("CreateScheduleException")
            .WithTags("Availability")
            .WithSummary("Create a one-off schedule exception without stranding existing appointments.")
            .Produces<ScheduleExceptionResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateScheduleExceptionRequest>>();
    }
}
