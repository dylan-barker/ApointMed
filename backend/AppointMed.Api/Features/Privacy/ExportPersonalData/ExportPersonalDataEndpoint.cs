using AppointMed.Api.Common.Endpoints;
using AppointMed.Api.Common.Handlers;
using AppointMed.Api.Common.Results;
using AppointMed.Api.Features.Privacy.Shared;

namespace AppointMed.Api.Features.Privacy.ExportPersonalData;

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
