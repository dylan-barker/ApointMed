using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.Holidays.DeactivateHoliday;

public sealed class DeactivateHolidayEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/api/holidays/{id:guid}", static async (
                Guid id,
                IRequestHandler<DeactivateHolidayRequest, Result> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new DeactivateHolidayRequest { Id = id },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.HolidaysManage))
            .WithName("DeactivateHoliday")
            .WithTags("Availability")
            .WithSummary("Deactivate a clinic holiday.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
