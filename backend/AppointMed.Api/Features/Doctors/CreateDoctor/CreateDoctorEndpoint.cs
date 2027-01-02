using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Doctors.CreateDoctor;

public sealed class CreateDoctorEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/doctors", static async (
                CreateDoctorRequest request,
                IRequestHandler<CreateDoctorRequest, Result<DoctorProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/doctors/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.DoctorsManage))
            .WithName("CreateDoctor")
            .WithTags("Doctors")
            .WithSummary("Create a doctor account with specialties and offered services.")
            .Produces<DoctorProfileResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateDoctorRequest>>();
    }
}
