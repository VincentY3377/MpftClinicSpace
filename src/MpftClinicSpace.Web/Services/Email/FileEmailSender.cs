using Microsoft.Extensions.Options;

namespace MpftClinicSpace.Web.Services.Email;

/// <summary>
/// Development email capture: writes each message to a standard .eml file, which can be
/// opened in Outlook or any text editor. No mail server is needed.
/// </summary>
public sealed class FileEmailSender(
    IOptions<EmailOptions> options,
    IWebHostEnvironment environment,
    TimeProvider time,
    ILogger<FileEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var settings = options.Value;
        var directory = Path.IsPathRooted(settings.PickupDirectory)
            ? settings.PickupDirectory
            : Path.Combine(environment.ContentRootPath, settings.PickupDirectory);
        Directory.CreateDirectory(directory);

        var mime = MimeMessageFactory.Create(message, settings, time);
        var fileName = $"{time.GetUtcNow():yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.eml";
        var path = Path.Combine(directory, fileName);

        await using (var stream = File.Create(path))
        {
            await mime.WriteToAsync(stream, cancellationToken);
        }

        logger.LogInformation("Email \"{Subject}\" written to {Path}.", message.Subject, path);
    }
}
