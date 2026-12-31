using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Customers.Shared;

namespace ApointMed.Api.Features.Customers.UpdateCustomer;

public sealed class UpdateCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/customers/{id:guid}", static async (
                Guid id,
                UpdateCustomerRequest request,
                IRequestHandler<UpdateCustomerRequest, Result<CustomerProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request with { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("UpdateCustomer")
            .WithTags("Customers")
            .WithSummary("Update a customer profile. Patients may only update their own profile.")
            .Produces<CustomerProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<UpdateCustomerRequest>>();
    }
}
