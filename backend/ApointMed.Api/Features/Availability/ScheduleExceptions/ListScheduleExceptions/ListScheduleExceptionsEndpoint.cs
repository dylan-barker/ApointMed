using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Availability.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Availability.ScheduleExceptions.ListScheduleExceptions;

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
