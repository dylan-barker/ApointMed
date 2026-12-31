using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.Holidays.ListHolidays;

public sealed class ListHolidaysEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/holidays", static async (
                [AsParameters] ListHolidaysRequest request,
                IRequestHandler<ListHolidaysRequest, Result<IReadOnlyList<HolidayResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.HolidaysManage))
            .WithName("ListHolidays")
            .WithTags("Availability")
            .WithSummary("List clinic holidays, optionally filtered by date range and active state.")
            .Produces<IReadOnlyList<HolidayResponse>>()
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListHolidaysRequest>>();
    }
}
