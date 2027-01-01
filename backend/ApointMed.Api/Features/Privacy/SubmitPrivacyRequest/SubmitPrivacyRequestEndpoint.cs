using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Common.Validation;
using ApointMed.Api.Features.Privacy.Shared;

namespace ApointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/privacy/requests", static async (
                SubmitPrivacyRequestRequest request,
                IRequestHandler<SubmitPrivacyRequestRequest, Result<PrivacyRequestResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(request, cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("SubmitPrivacyRequest")
            .WithTags("Privacy")
            .WithSummary("Submit a personal-data access or deletion request.")
            .Produces<PrivacyRequestResponse>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .AddEndpointFilter<ValidationFilter<SubmitPrivacyRequestRequest>>();
    }
}
