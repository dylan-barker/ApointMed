using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;

namespace AppointMed.Api.Features.Clinic.GetClinicTimeZone;

public sealed class GetClinicTimeZoneEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/clinic/time-zone", static async (
                IRequestHandler<GetClinicTimeZoneRequest, Result<ClinicTimeZoneResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetClinicTimeZoneRequest(), cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.AuthenticatedUser)
            .WithName("GetClinicTimeZone")
            .WithTags("Clinic")
            .WithSummary("Get the clinic time zone used to display appointment times.")
            .Produces<ClinicTimeZoneResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
