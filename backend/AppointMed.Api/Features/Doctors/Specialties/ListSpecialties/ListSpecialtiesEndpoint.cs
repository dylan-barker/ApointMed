using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Pagination;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Doctors.Shared;

namespace AppointMed.Api.Features.Doctors.Specialties.ListSpecialties;

public sealed class ListSpecialtiesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/specialties", static async (
                [AsParameters] ListSpecialtiesRequest request,
                IRequestHandler<ListSpecialtiesRequest, Result<PagedResult<SpecialtyResponse>>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ListSpecialties")
            .WithTags("Specialties")
            .WithSummary("List and page medical specialties.")
            .Produces<PagedResult<SpecialtyResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<ListSpecialtiesRequest>>();
    }
}
