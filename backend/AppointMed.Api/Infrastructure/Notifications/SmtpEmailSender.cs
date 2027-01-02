using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace AppointMed.Api.Infrastructure.Notifications;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly SmtpOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host))
        {
            throw new InvalidOperationException("Smtp:Host is not configured.");
        }

        using var client = new SmtpClient(_options.Host, _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = string.IsNullOrWhiteSpace(_options.UserName),
        };

        if (!string.IsNullOrWhiteSpace(_options.UserName))
        {
            client.Credentials = new NetworkCredential(_options.UserName, _options.Password);
        }

        using var mailMessage = new MailMessage
        {
            From = new MailAddress(_options.FromAddress, _options.FromName),
            Subject = message.Subject,
            Body = message.TextBody,
            IsBodyHtml = false,
        };
        mailMessage.To.Add(message.To);

        await client.SendMailAsync(mailMessage, cancellationToken);

        _logger.LogInformation(
            "Email sent. Subject: {Subject}, RecipientDomain: {RecipientDomain}",
            message.Subject,
            GetDomain(message.To));
    }

    private static string GetDomain(string email)
    {
        var separatorIndex = email.LastIndexOf('@');
        return separatorIndex >= 0 && separatorIndex < email.Length - 1
            ? email[(separatorIndex + 1)..]
            : "unknown";
    }
}
