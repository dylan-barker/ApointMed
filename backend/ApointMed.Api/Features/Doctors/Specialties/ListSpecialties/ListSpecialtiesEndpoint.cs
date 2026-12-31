using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Pagination;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Doctors.Shared;

namespace ApointMed.Api.Features.Doctors.Specialties.ListSpecialties;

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
