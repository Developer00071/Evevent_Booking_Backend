namespace Infrastructure.Email;

/// <summary>A dequeued email; <see cref="Receipt"/> identifies it for acknowledgement.</summary>
public sealed record QueuedEmail(EmailMessage Message, string Receipt);

/// <summary>Queue between the request (producer) and <see cref="EmailDispatcher"/> (consumer).</summary>
public interface IEmailQueue
{
    ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default);

    /// <summary>Waits for the next email.</summary>
    Task<QueuedEmail> DequeueAsync(CancellationToken cancellationToken);

    /// <summary>The email was delivered: remove it from the in-flight list.</summary>
    Task AcknowledgeAsync(QueuedEmail email);

    /// <summary>Delivery failed permanently: keep the email for investigation.</summary>
    Task DeadLetterAsync(QueuedEmail email);

    /// <summary>Returns emails left in flight by a crashed instance back to the queue.</summary>
    Task RecoverAsync(CancellationToken cancellationToken);
}
