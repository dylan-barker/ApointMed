using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;

public sealed class CreateWorkingHoursEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/doctors/{doctorId:guid}/working-hours", static async (
                Guid doctorId,
                CreateWorkingHoursRequest request,
                IRequestHandler<CreateWorkingHoursRequest, Result<WorkingHoursResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { DoctorId = doctorId }, cancellationToken);
                return result.IsSuccess
                    ? Results.Created(
                        $"/api/doctors/{doctorId}/working-hours/{result.Value.Id}",
                        result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("CreateWorkingHours")
            .WithTags("Availability")
            .WithSummary("Add an active weekly working-hours period for a doctor.")
            .Produces<WorkingHoursResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateWorkingHoursRequest>>();
    }
}
