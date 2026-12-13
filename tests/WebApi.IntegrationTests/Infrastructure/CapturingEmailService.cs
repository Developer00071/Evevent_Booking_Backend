using System.Collections.Concurrent;
using Application.Abstractions.Email;
using Application.DTOs;

namespace WebApi.IntegrationTests.Infrastructure;

/// <summary>Records emails instead of sending them, so tests can follow confirmation and reset links.</summary>
public sealed class CapturingEmailService : IEmailService
{
    public sealed record SentEmail(string Kind, string To, string? Link);

    public ConcurrentQueue<SentEmail> Sent { get; } = new();

    public SentEmail? LastTo(string email, string kind) =>
        Sent.LastOrDefault(sent => sent.To == email && sent.Kind == kind);

    public Task SendEmailConfirmationAsync(string email, string fullName, string confirmationLink, CancellationToken cancellationToken = default) =>
        Record("confirm", email, confirmationLink);

    public Task SendPasswordResetAsync(string email, string fullName, string resetLink, CancellationToken cancellationToken = default) =>
        Record("reset", email, resetLink);

    public Task SendOrderConfirmationAsync(string email, string fullName, OrderDto order, CancellationToken cancellationToken = default) =>
        Record("order", email, null);

    public Task SendEventCancelledAsync(string email, string fullName, string eventTitle, DateTime eventStart, int orderId,
        decimal refundAmount, CancellationToken cancellationToken = default) =>
        Record("cancelled", email, null);

    private Task Record(string kind, string to, string? link)
    {
        Sent.Enqueue(new SentEmail(kind, to, link));
        return Task.CompletedTask;
    }
}
