using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.WorkingHours.UpdateWorkingHours;

public sealed class UpdateWorkingHoursEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/doctors/{doctorId:guid}/working-hours/{id:guid}", static async (
                Guid doctorId,
                Guid id,
                UpdateWorkingHoursRequest request,
                IRequestHandler<UpdateWorkingHoursRequest, Result<WorkingHoursResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    request with { DoctorId = doctorId, Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("UpdateWorkingHours")
            .WithTags("Availability")
            .WithSummary("Update or deactivate a doctor's working-hours period.")
            .Produces<WorkingHoursResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateWorkingHoursRequest>>();
    }
}
