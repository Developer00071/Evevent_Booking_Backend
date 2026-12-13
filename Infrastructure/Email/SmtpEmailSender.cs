using Application.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace Infrastructure.Email;

/// <summary>Sends email through an SMTP server with MailKit (TLS on 587/465, authentication when configured).</summary>
public sealed class SmtpEmailSender(SmtpOptions options) : IEmailSender
{
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        using var client = new SmtpClient { Timeout = 30_000 };
        var security = !options.UseSsl
            ? SecureSocketOptions.None
            : options.Port == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

        await client.ConnectAsync(options.Host, options.Port, security, cancellationToken);
        if (!string.IsNullOrEmpty(options.Username))
        {
            await client.AuthenticateAsync(options.Username, options.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new SendRequest(MimeMessageFactory.Create(message, options)), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);
    }
}
