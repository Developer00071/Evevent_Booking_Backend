using Application.DTOs;

namespace Application.Abstractions.Email;

/// <summary>
/// Transactional emails. Calls only render and queue the message and return immediately;
/// delivery happens in the background, so a mail server problem never breaks the calling request.
/// </summary>
public interface IEmailService
{
    Task SendEmailConfirmationAsync(string email, string fullName, string confirmationLink, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(string email, string fullName, string resetLink, CancellationToken cancellationToken = default);

    /// <summary>Sent after an order is paid: order summary and ticket codes.</summary>
    Task SendOrderConfirmationAsync(string email, string fullName, OrderDto order, CancellationToken cancellationToken = default);

    /// <summary>Sent to every buyer when the organizer cancels an event.</summary>
    Task SendEventCancelledAsync(string email, string fullName, string eventTitle, DateTime eventStart, int orderId,
        decimal refundAmount, CancellationToken cancellationToken = default);
}
