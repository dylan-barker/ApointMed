using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Doctors.UpdateDoctor;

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
