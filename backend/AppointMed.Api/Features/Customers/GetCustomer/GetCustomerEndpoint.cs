using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Customers.Shared;

namespace AppointMed.Api.Features.Customers.GetCustomer;

public sealed class GetCustomerEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/customers/{id:guid}", static async (
                Guid id,
                IRequestHandler<GetCustomerRequest, Result<CustomerProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetCustomerRequest { Id = id }, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetCustomer")
            .WithTags("Customers")
            .WithSummary("View a customer profile. Patients may only view their own profile.")
            .Produces<CustomerProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
