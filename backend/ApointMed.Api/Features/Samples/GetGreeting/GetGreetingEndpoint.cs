using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;

namespace ApointMed.Api.Features.Samples.GetGreeting;

public sealed class GetGreetingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/samples/greeting", static async (
                [AsParameters] GetGreetingRequest request,
                IRequestHandler<GetGreetingRequest, Result<GetGreetingResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .AllowAnonymous()
            .WithName("GetGreeting")
            .WithTags("Samples")
            .WithSummary("Sample slice used to verify endpoint discovery, validation and error responses.")
            .Produces<GetGreetingResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<GetGreetingRequest>>();
    }
}
