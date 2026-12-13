using System.Threading.Channels;

namespace Infrastructure.Email;

/// <summary>In-process queue used when Redis is not configured. Emails are lost if the process stops.</summary>
public sealed class InMemoryEmailQueue : IEmailQueue
{
    private readonly Channel<EmailMessage> channel = Channel.CreateUnbounded<EmailMessage>(
        new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
        channel.Writer.WriteAsync(message, cancellationToken);

    public async Task<QueuedEmail> DequeueAsync(CancellationToken cancellationToken)
    {
        var message = await channel.Reader.ReadAsync(cancellationToken);
        return new QueuedEmail(message, message.Id);
    }

    public Task AcknowledgeAsync(QueuedEmail email) => Task.CompletedTask;

    public Task DeadLetterAsync(QueuedEmail email) => Task.CompletedTask;

    public Task RecoverAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
