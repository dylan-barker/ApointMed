using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.Holidays.CreateHoliday;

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
