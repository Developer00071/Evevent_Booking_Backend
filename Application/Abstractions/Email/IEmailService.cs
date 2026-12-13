namespace Application.Abstractions.Email;

/// <summary>Sends transactional emails. Failures are logged and never break the calling request.</summary>
public interface IEmailService
{
    Task SendEmailConfirmationAsync(string email, string fullName, string confirmationLink, CancellationToken cancellationToken = default);
    Task SendPasswordResetAsync(string email, string fullName, string resetLink, CancellationToken cancellationToken = default);
}
