using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;

namespace AppointMed.Api.Features.Samples.GetGreeting;

public sealed class GetGreetingHandler : IRequestHandler<GetGreetingRequest, Result<GetGreetingResponse>>
{
    public Task<Result<GetGreetingResponse>> HandleAsync(
        GetGreetingRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();

        if (string.Equals(name, "nobody", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(Result<GetGreetingResponse>.Failure(
                Error.NotFound("sample_not_found", "No sample record was found for that name.")));
        }

        return Task.FromResult(Result<GetGreetingResponse>.Success(
            new GetGreetingResponse($"Hello, {name}!")));
    }
}
