using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.BlockedPeriods.UpdateBlockedPeriod;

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
