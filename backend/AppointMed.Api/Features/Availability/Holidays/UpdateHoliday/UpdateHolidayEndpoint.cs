using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.Holidays.UpdateHoliday;

public sealed class UpdateHolidayEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/holidays/{id:guid}", static async (
                Guid id,
                UpdateHolidayRequest request,
                IRequestHandler<UpdateHolidayRequest, Result<HolidayResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.HolidaysManage))
            .WithName("UpdateHoliday")
            .WithTags("Availability")
            .WithSummary("Update a clinic holiday when no existing appointments would be stranded.")
            .Produces<HolidayResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateHolidayRequest>>();
    }
}
