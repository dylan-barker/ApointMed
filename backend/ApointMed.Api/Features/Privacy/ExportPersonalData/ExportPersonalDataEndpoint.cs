using ApointMed.Api.Common.Endpoints;
using ApointMed.Api.Common.Handlers;
using ApointMed.Api.Common.Results;
using ApointMed.Api.Features.Privacy.Shared;

namespace ApointMed.Api.Features.Privacy.ExportPersonalData;

public sealed class ExportPersonalDataEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/privacy/export", static async (
                IRequestHandler<ExportPersonalDataRequest, Result<PersonalDataExportResponse>> handler,
                CancellationToken cancellationToken) =>
            {
                var result = await handler.HandleAsync(new ExportPersonalDataRequest(), cancellationToken);
                return result.ToHttpResult();
            })
            .RequireAuthorization()
            .WithName("ExportPersonalData")
            .WithTags("Privacy")
            .WithSummary("Export the signed-in user's personal data.")
            .Produces<PersonalDataExportResponse>();
    }
}
