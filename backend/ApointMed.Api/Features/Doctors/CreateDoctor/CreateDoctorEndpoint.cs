using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Doctors.CreateDoctor;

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
