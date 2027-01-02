using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.WorkingHours.ListWorkingHours;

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
