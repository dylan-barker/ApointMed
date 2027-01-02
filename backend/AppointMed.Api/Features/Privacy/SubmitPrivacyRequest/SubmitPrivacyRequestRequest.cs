using AppointMed.Api.Domain.Enums;

namespace AppointMed.Api.Features.Privacy.SubmitPrivacyRequest;

public sealed class SubmitPrivacyRequestRequest
{
    public PrivacyRequestType Type { get; init; }
}
