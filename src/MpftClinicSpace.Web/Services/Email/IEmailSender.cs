namespace MpftClinicSpace.Web.Services.Email;

/// <summary>Delivers an email. Implementations: SMTP, or writing .eml files for local development.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
