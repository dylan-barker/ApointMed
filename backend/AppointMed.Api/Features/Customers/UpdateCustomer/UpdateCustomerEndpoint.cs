using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Common.Validation;
using AppointMed.Api.Features.Customers.Shared;

namespace AppointMed.Api.Features.Customers.UpdateCustomer;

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
