using System.Globalization;
using System.Text;
using Application.Abstractions.Email;
using Application.Abstractions.Media;
using Application.DTOs;
using Application.Options;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Email;

/// <summary>
/// Renders the HTML template and puts the email into the queue. Never throws:
/// a problem with emails is logged and does not fail the user's request.
/// </summary>
public sealed class QueuedEmailService(
    IEmailQueue queue,
    EmailTemplateRenderer renderer,
    AuthOptions authOptions,
    IQrCodeGenerator qrCodeGenerator,
    ILogger<QueuedEmailService> logger) : IEmailService
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public Task SendEmailConfirmationAsync(string email, string fullName, string confirmationLink, CancellationToken cancellationToken = default)
    {
        const string subject = "Confirm your email";
        var html = renderer.Render("ConfirmEmail", subject, "Confirm your email address to activate your account.",
            new Dictionary<string, string>
            {
                ["Name"] = fullName,
                ["Link"] = confirmationLink,
                ["Hours"] = authOptions.EmailConfirmationTokenHours.ToString(Invariant)
            });
        var text = $"Hi {fullName},\n\nConfirm your email address by opening this link:\n{confirmationLink}\n\n" +
                   $"The link is valid for {authOptions.EmailConfirmationTokenHours} hours.";
        return EnqueueAsync(email, fullName, subject, html, text, cancellationToken);
    }

    public Task SendPasswordResetAsync(string email, string fullName, string resetLink, CancellationToken cancellationToken = default)
    {
        const string subject = "Reset your password";
        var html = renderer.Render("ResetPassword", subject, "Use this link to choose a new password.",
            new Dictionary<string, string>
            {
                ["Name"] = fullName,
                ["Link"] = resetLink,
                ["Minutes"] = authOptions.PasswordResetTokenMinutes.ToString(Invariant)
            });
        var text = $"Hi {fullName},\n\nTo choose a new password open this link:\n{resetLink}\n\n" +
                   $"The link is valid for {authOptions.PasswordResetTokenMinutes} minutes. If you didn't request it, ignore this email.";
        return EnqueueAsync(email, fullName, subject, html, text, cancellationToken);
    }

    public Task SendOrderConfirmationAsync(string email, string fullName, OrderDto order, CancellationToken cancellationToken = default)
    {
        var eventTitle = order.Tickets.FirstOrDefault()?.EventTitle ?? "your event";
        var subject = $"Your tickets for {eventTitle} (order #{order.Id})";

        var rows = new StringBuilder();
        var passes = new StringBuilder();
        var images = new List<EmailImage>();
        var text = new StringBuilder($"Hi {fullName},\n\nPayment for order #{order.Id} was received. Your tickets for {eventTitle}:\n\n");
        foreach (var ticket in order.Tickets)
        {
            rows.Append("<tr>")
                .Append("<td style=\"padding:10px;border-top:1px solid #e5e7eb;\">").Append(EmailTemplateRenderer.Encode(ticket.TicketTypeName)).Append("</td>")
                .Append("<td style=\"padding:10px;border-top:1px solid #e5e7eb;font-family:Consolas,monospace;font-size:12px;\">").Append(ticket.Code).Append("</td>")
                .Append("<td align=\"right\" style=\"padding:10px;border-top:1px solid #e5e7eb;\">").Append(Money(ticket.Price)).Append("</td>")
                .Append("</tr>");
            text.Append($"- {ticket.TicketTypeName}: {ticket.Code} ({Money(ticket.Price)})\n");

            // One QR code per ticket, embedded in the email (cid:) so it is visible without loading external images.
            var contentId = $"qr-{ticket.Code:N}";
            images.Add(new EmailImage(contentId, qrCodeGenerator.GeneratePng(ticket.Code.ToString(), pixelsPerModule: 6)));
            passes.Append("<div style=\"display:inline-block;vertical-align:top;margin:6px;border:1px solid #e5e7eb;border-radius:12px;padding:12px;text-align:center;\">")
                .Append("<img src=\"cid:").Append(contentId).Append("\" width=\"150\" height=\"150\" alt=\"QR code ").Append(ticket.Code).Append("\" style=\"display:block;\">")
                .Append("<div style=\"font-size:12px;font-weight:600;margin-top:6px;\">").Append(EmailTemplateRenderer.Encode(ticket.TicketTypeName)).Append("</div>")
                .Append("</div>");
        }
        text.Append($"\nTotal: {Money(order.TotalAmount)}\n\nShow the ticket code at the entrance.");

        var html = renderer.Render("OrderConfirmed", subject, $"Order #{order.Id} is paid. Your tickets are inside.",
            new Dictionary<string, string>
            {
                ["Name"] = fullName,
                ["OrderId"] = order.Id.ToString(Invariant),
                ["EventTitle"] = eventTitle,
                ["Total"] = Money(order.TotalAmount)
            },
            new Dictionary<string, string> { ["TicketRows"] = rows.ToString(), ["QrCodes"] = passes.ToString() });
        return EnqueueAsync(email, fullName, subject, html, text.ToString(), cancellationToken, images);
    }

    public Task SendEventCancelledAsync(string email, string fullName, string eventTitle, DateTime eventStart, int orderId,
        decimal refundAmount, CancellationToken cancellationToken = default)
    {
        var subject = $"Cancelled: {eventTitle}";
        var date = eventStart.ToString("dddd, MMMM d, yyyy 'at' HH:mm 'UTC'", Invariant);
        var refundText = refundAmount > 0
            ? $"A refund of {Money(refundAmount)} will be returned to your original payment method."
            : "No payment was taken for this order.";

        var html = renderer.Render("EventCancelled", subject, $"{eventTitle} has been cancelled.",
            new Dictionary<string, string>
            {
                ["Name"] = fullName,
                ["EventTitle"] = eventTitle,
                ["EventDate"] = date,
                ["OrderId"] = orderId.ToString(Invariant),
                ["RefundText"] = refundText
            });
        var text = $"Hi {fullName},\n\n{eventTitle} ({date}) has been cancelled by the organizer.\n" +
                   $"Your order #{orderId} has been cancelled. {refundText}";
        return EnqueueAsync(email, fullName, subject, html, text, cancellationToken);
    }

    private async Task EnqueueAsync(string to, string toName, string subject, string html, string text,
        CancellationToken cancellationToken, IReadOnlyList<EmailImage>? images = null)
    {
        try
        {
            await queue.EnqueueAsync(new EmailMessage(to, toName, subject, html, text) { Images = images ?? [] }, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Failed to queue email '{Subject}' to {To}.", subject, to);
        }
    }

    private static string Money(decimal amount) => amount.ToString("N2", Invariant);
}
