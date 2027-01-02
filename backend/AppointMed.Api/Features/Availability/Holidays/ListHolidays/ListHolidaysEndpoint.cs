using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.Holidays.ListHolidays;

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
