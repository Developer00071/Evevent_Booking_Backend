using Application.Options;
using MimeKit;
using MimeKit.Utils;

namespace Infrastructure.Email;

/// <summary>Delivers one rendered email (SMTP or pickup directory).</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

internal static class MimeMessageFactory
{
    public static MimeMessage Create(EmailMessage message, SmtpOptions options)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(options.FromName, options.From));
        mime.To.Add(new MailboxAddress(message.ToName, message.To));
        mime.Subject = message.Subject;
        var body = new BodyBuilder { HtmlBody = message.HtmlBody, TextBody = message.TextBody };
        foreach (var image in message.Images)
        {
            var resource = body.LinkedResources.Add($"{image.ContentId}.png", image.Png, new ContentType("image", "png"));
            resource.ContentId = image.ContentId;
        }

        mime.Body = body.ToMessageBody();
        return mime;
    }
}
