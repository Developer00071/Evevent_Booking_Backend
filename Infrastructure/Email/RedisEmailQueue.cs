using System.Text.Json;
using StackExchange.Redis;

namespace Infrastructure.Email;

/// <summary>
/// Durable queue in Redis lists (reliable-queue pattern): an email is atomically moved from "queue" to
/// "processing" while it is being sent and removed only after successful delivery. Emails survive restarts,
/// and several API instances can share the queue.
/// </summary>
public sealed class RedisEmailQueue(IConnectionMultiplexer redis) : IEmailQueue
{
    private const string QueueKey = "eventbooking:emails:queue";
    private const string ProcessingKey = "eventbooking:emails:processing";
    private const string DeadLetterKey = "eventbooking:emails:dead";
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private IDatabase Database => redis.GetDatabase();

    public async ValueTask EnqueueAsync(EmailMessage message, CancellationToken cancellationToken = default) =>
        await Database.ListLeftPushAsync(QueueKey, JsonSerializer.Serialize(message));

    public async Task<QueuedEmail> DequeueAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var raw = await Database.ListMoveAsync(QueueKey, ProcessingKey, ListSide.Right, ListSide.Left);
                if (raw.HasValue)
                {
                    var json = raw.ToString();
                    return new QueuedEmail(JsonSerializer.Deserialize<EmailMessage>(json)!, json);
                }
            }
            catch (RedisException)
            {
                // Redis is temporarily unavailable: wait and try again.
            }

            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    public Task AcknowledgeAsync(QueuedEmail email) => Database.ListRemoveAsync(ProcessingKey, email.Receipt, 1);

    public async Task DeadLetterAsync(QueuedEmail email)
    {
        var transaction = Database.CreateTransaction();
        _ = transaction.ListRemoveAsync(ProcessingKey, email.Receipt, 1);
        _ = transaction.ListLeftPushAsync(DeadLetterKey, email.Receipt);
        await transaction.ExecuteAsync();
    }

    public async Task RecoverAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested &&
               (await Database.ListMoveAsync(ProcessingKey, QueueKey, ListSide.Right, ListSide.Right)).HasValue)
        {
        }
    }
}
