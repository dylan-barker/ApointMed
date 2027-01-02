using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Availability.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;

public sealed class ListScheduleExceptionsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/doctors/{doctorId:guid}/schedule-exceptions", static async (
                Guid doctorId,
                [AsParameters] ListScheduleExceptionsRequest request,
                IRequestHandler<ListScheduleExceptionsRequest, Result<IReadOnlyList<ScheduleExceptionResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(
                    new ListScheduleExceptionsRequest
                    {
                        DoctorId = doctorId,
                        From = request.From,
                        To = request.To,
                    },
                    cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.SchedulesManage))
            .WithName("ListScheduleExceptions")
            .WithTags("Availability")
            .WithSummary("List a doctor's one-off schedule exceptions.")
            .Produces<IReadOnlyList<ScheduleExceptionResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListScheduleExceptionsRequest>>();
    }
}
