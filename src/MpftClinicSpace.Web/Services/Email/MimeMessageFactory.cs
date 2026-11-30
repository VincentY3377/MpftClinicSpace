using MimeKit;
using MimeKit.Text;

namespace MpftClinicSpace.Web.Services.Email;

internal static class MimeMessageFactory
{
    public static MimeMessage Create(EmailMessage message, EmailOptions options, TimeProvider time)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
        mime.To.Add(new MailboxAddress(message.ToName, message.ToAddress));
        mime.Subject = message.Subject;
        mime.Date = time.GetUtcNow();
        mime.Body = new TextPart(TextFormat.Plain) { Text = message.TextBody };
        return mime;
    }
}
