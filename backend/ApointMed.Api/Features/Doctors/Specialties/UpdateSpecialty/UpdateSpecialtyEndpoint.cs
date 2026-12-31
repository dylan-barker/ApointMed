using ApointMed.Api.Common.Authorization;
using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;
using ApointMed.Api.Infrastructure.Identity;

namespace ApointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;

public sealed class UpdateSpecialtyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/specialties/{id:guid}", static async (
                Guid id,
                UpdateSpecialtyRequest request,
                IRequestHandler<UpdateSpecialtyRequest, Result<SpecialtyResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization(AuthorizationPolicies.Permission(Permissions.DoctorsManage))
            .WithName("UpdateSpecialty")
            .WithTags("Specialties")
            .WithSummary("Update a medical specialty.")
            .Produces<SpecialtyResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateSpecialtyRequest>>();
    }
}
