namespace AppointMed.Api.Infrastructure.Notifications;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}

public sealed record EmailMessage(
    string To,
    string Subject,
    string TextBody,
    string HtmlBody);
