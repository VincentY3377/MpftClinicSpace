using MailKit.Security;

namespace MpftClinicSpace.Web.Services.Email;

public enum EmailDeliveryMode
{
    /// <summary>Write each email to an .eml file in <see cref="EmailOptions.PickupDirectory"/>.</summary>
    File = 0,

    /// <summary>Send through the SMTP server in <see cref="EmailOptions.Smtp"/>.</summary>
    Smtp = 1
}

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public EmailDeliveryMode Mode { get; set; } = EmailDeliveryMode.File;

    public string FromAddress { get; set; } = "no-reply@clinicspace.mpft.example";

    public string FromName { get; set; } = "MPFT Clinic Space";

    /// <summary>Relative paths are resolved against the application's content root.</summary>
    public string PickupDirectory { get; set; } = "App_Data/emails";

    public SmtpOptions Smtp { get; set; } = new();
}

public sealed class SmtpOptions
{
    public string Host { get; set; } = "localhost";

    public int Port { get; set; } = 25;

    public SecureSocketOptions SecureSocketOptions { get; set; } = SecureSocketOptions.None;

    public string? Username { get; set; }

    public string? Password { get; set; }
}
