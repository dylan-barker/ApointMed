using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Customers.Shared;

namespace AppointMed.Api.Features.Customers.GetMyCustomerProfile;

public sealed class GetMyCustomerProfileEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/customers/me", static async (
                IRequestHandler<GetMyCustomerProfileRequest, Result<CustomerProfileResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new GetMyCustomerProfileRequest(), cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("GetMyCustomerProfile")
            .WithTags("Customers")
            .WithSummary("View the signed-in patient's own customer profile.")
            .Produces<CustomerProfileResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
