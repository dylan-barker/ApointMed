using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.WorkingHours.ListWorkingHours;

public sealed class ListWorkingHoursEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/doctors/{doctorId:guid}/working-hours", static async (
                Guid doctorId,
                IRequestHandler<ListWorkingHoursRequest, Result<IReadOnlyList<WorkingHoursResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new ListWorkingHoursRequest { DoctorId = doctorId },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("ListWorkingHours")
            .WithTags("Availability")
            .WithSummary("List a doctor's weekly working hours.")
            .Produces<IReadOnlyList<WorkingHoursResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
