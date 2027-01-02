using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.Holidays.CreateHoliday;

public sealed class CreateHolidayEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/holidays", static async (
                CreateHolidayRequest request,
                IRequestHandler<CreateHolidayRequest, Result<HolidayResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/holidays/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.HolidaysManage))
            .WithName("CreateHoliday")
            .WithTags("Availability")
            .WithSummary("Add a clinic holiday when no existing appointments would be stranded.")
            .Produces<HolidayResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateHolidayRequest>>();
    }
}
