using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Doctors.UpdateDoctor;

public sealed class UpdateDoctorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/doctors/{id:guid}", static async (
                Guid id,
                UpdateDoctorRequest request,
                IRequestHandler<UpdateDoctorRequest, Result<DoctorProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.DoctorsManage))
            .WithName("UpdateDoctor")
            .WithTags("Doctors")
            .WithSummary("Update a doctor profile, specialties and offered services.")
            .Produces<DoctorProfileResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateDoctorRequest>>();
    }
}
