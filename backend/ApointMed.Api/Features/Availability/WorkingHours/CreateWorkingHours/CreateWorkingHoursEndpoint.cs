using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.WorkingHours.CreateWorkingHours;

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
