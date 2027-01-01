using ApointMed.Api.Domain.Enums;

namespace ApointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestRequest
{
    public PrivacyRequestType Type { get; init; }
}
