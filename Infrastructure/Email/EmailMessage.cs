namespace Infrastructure.Email;

/// <summary>Inline PNG image of an email.</summary>
public sealed record EmailImage(string ContentId, byte[] Png);

/// <summary>A rendered email waiting in the queue. Serialized to JSON when the Redis queue is used.</summary>
public sealed record EmailMessage(
    string To,
    string ToName,
    string Subject,
    string HtmlBody,
    string TextBody,
    int Attempt = 0)
{
    /// <summary>Images embedded in the HTML and referenced as <c>cid:ContentId</c> (e.g. ticket QR codes).</summary>
    public IReadOnlyList<EmailImage> Images { get; init; } = [];

    public string Id { get; init; } = Guid.NewGuid().ToString("N");
}
