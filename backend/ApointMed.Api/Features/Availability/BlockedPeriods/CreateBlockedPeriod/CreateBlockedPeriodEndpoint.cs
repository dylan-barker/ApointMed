using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.BlockedPeriods.CreateBlockedPeriod;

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
