using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Doctors.Specialties.CreateSpecialty;

public sealed class CreateSpecialtyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/specialties", static async (
                CreateSpecialtyRequest request,
                IRequestHandler<CreateSpecialtyRequest, Result<SpecialtyResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.IsSuccess
                    ? Results.Created($"/api/specialties/{result.Value.Id}", result.Value)
                    : result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.DoctorsManage))
            .WithName("CreateSpecialty")
            .WithTags("Specialties")
            .WithSummary("Create a medical specialty.")
            .Produces<SpecialtyResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<CreateSpecialtyRequest>>();
    }
}
