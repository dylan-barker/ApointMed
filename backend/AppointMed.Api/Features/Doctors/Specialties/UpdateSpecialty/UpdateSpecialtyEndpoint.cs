using AppointMed.Api.Common.Authorization;
using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Doctors.Shared;
using AppointMed.Api.Infrastructure.Identity;

namespace AppointMed.Api.Features.Doctors.Specialties.UpdateSpecialty;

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
