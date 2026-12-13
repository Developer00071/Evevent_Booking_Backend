namespace Infrastructure.Email;

/// <summary>A rendered email waiting in the queue. Serialized to JSON when the Redis queue is used.</summary>
public sealed record EmailMessage(
    string To,
    string ToName,
    string Subject,
    string HtmlBody,
    string TextBody,
    int Attempt = 0)
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");
}
