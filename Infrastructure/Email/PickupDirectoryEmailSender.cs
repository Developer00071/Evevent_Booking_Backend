using Application.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Email;

/// <summary>
/// Development sender: saves every email as an .eml file (open it with a mail client or a browser extension)
/// instead of sending it. Useful when no SMTP server is available locally.
/// </summary>
public sealed class PickupDirectoryEmailSender(
    SmtpOptions options,
    IHostEnvironment environment,
    ILogger<PickupDirectoryEmailSender> logger) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        // A relative path is resolved against the content root (the WebApi folder when using dotnet run).
        var directory = Path.GetFullPath(Path.Combine(environment.ContentRootPath, options.PickupDirectory));
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{message.Id}.eml");

        await using var stream = File.Create(path);
        await MimeMessageFactory.Create(message, options).WriteToAsync(stream, cancellationToken);
        logger.LogInformation("Email saved to {Path}", path);
    }
}
