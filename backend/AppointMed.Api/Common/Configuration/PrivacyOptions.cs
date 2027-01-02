namespace AppointMed.Api.Common.Configuration;

public sealed class PrivacyOptions
{
    public const string SectionName = "Privacy";

    public string NoticeVersion { get; set; } = "1.0";
}
