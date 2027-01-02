using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;

public sealed class CreateBlockedPeriodEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/doctors/{doctorId:guid}/blocked-periods", static async (
                Guid doctorId,
                CreateBlockedPeriodRequest request,
                IRequestHandler<CreateBlockedPeriodRequest, Result<BlockedPeriodResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { DoctorId = doctorId }, cancellationToken);
                return result.IsSuccess
                    ? Results.Created(
                        $"/api/doctors/{doctorId}/blocked-periods/{result.Value.Id}",
                        result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("CreateBlockedPeriod")
            .WithTags("Availability")
            .WithSummary("Block a doctor's time without stranding existing appointments.")
            .Produces<BlockedPeriodResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateBlockedPeriodRequest>>();
    }
}
