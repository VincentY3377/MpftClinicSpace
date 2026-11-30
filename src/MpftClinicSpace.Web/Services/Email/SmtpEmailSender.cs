using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;

namespace MpftClinicSpace.Web.Services.Email;

/// <summary>Sends email through a configurable SMTP server, such as smtp4dev locally or a relay in a live environment.</summary>
public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    TimeProvider time,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var mime = MimeMessageFactory.Create(message, settings, time);

        using var client = new SmtpClient { Timeout = 10_000 };
        await client.ConnectAsync(settings.Smtp.Host, settings.Smtp.Port, settings.Smtp.SecureSocketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(settings.Smtp.Username))
        {
            await client.AuthenticateAsync(settings.Smtp.Username, settings.Smtp.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(mime, cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        logger.LogInformation(
            "Email \"{Subject}\" sent via SMTP {Host}:{Port}.",
            message.Subject, settings.Smtp.Host, settings.Smtp.Port);
    }
}
