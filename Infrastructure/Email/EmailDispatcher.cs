using Application.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Email;

/// <summary>
/// Background worker that takes emails from the queue and delivers them with retries
/// (exponential backoff). After the last failed attempt the email goes to the dead-letter list.
/// </summary>
public sealed class EmailDispatcher(
    IEmailQueue queue,
    IEmailSender sender,
    SmtpOptions options,
    ILogger<EmailDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await queue.RecoverAsync(stoppingToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogWarning(exception, "Could not recover in-flight emails.");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            QueuedEmail email;
            try
            {
                email = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await DeliverAsync(email, stoppingToken);
        }
    }

    private async Task DeliverAsync(QueuedEmail email, CancellationToken stoppingToken)
    {
        var message = email.Message;
        for (var attempt = 1; attempt <= options.MaxAttempts; attempt++)
        {
            try
            {
                await sender.SendAsync(message, stoppingToken);
                await queue.AcknowledgeAsync(email);
                logger.LogInformation("Email '{Subject}' delivered to {To}.", message.Subject, message.To);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return; // stays in the processing list and is recovered on the next start
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Attempt {Attempt}/{MaxAttempts} to send '{Subject}' to {To} failed.",
                    attempt, options.MaxAttempts, message.Subject, message.To);
                if (attempt < options.MaxAttempts)
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), stoppingToken);
                }
            }
        }

        logger.LogError("Email '{Subject}' to {To} could not be delivered and was moved to the dead-letter list.",
            message.Subject, message.To);
        await queue.DeadLetterAsync(email);
    }
}
