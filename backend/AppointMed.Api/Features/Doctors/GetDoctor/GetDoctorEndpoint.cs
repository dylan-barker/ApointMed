using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Doctors.Shared;

namespace AppointMed.Api.Features.Doctors.GetDoctor;

public sealed class GetDoctorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/doctors/{id:guid}", static async (
                Guid id,
                IRequestHandler<GetDoctorRequest, Result<DoctorProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetDoctorRequest { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetDoctor")
            .WithTags("Doctors")
            .WithSummary("Retrieve a doctor profile with specialties and offered services.")
            .Produces<DoctorProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
