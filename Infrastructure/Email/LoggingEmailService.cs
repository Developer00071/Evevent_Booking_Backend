using Application.Abstractions.Email;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Email;

/// <summary>
/// Temporary email sender until SMTP is added: logs that an email was sent.
/// The link itself (it contains a one-time token) is written to the log only in Development.
/// </summary>
public sealed class LoggingEmailService(ILogger<LoggingEmailService> logger, IHostEnvironment environment) : IEmailService
{
    public Task SendEmailConfirmationAsync(string email, string fullName, string confirmationLink, CancellationToken cancellationToken = default) =>
        Log("Confirm your email", email, confirmationLink);

    public Task SendPasswordResetAsync(string email, string fullName, string resetLink, CancellationToken cancellationToken = default) =>
        Log("Reset your password", email, resetLink);

    private Task Log(string subject, string email, string link)
    {
        if (environment.IsDevelopment())
        {
            logger.LogInformation("Email '{Subject}' to {Email}. Link (Development only): {Link}", subject, email, link);
        }
        else
        {
            logger.LogInformation("Email '{Subject}' to {Email} queued.", subject, email);
        }

        return Task.CompletedTask;
    }
}
