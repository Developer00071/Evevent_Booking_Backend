using Application.DTOs.Auth;
using FluentValidation;

namespace Application.Validators;

public class RegisterDtoValidator<T> : AbstractValidator<T> where T : RegisterDto
{
    public RegisterDtoValidator()
    {
        RuleFor(dto => dto.FullName).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Email).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(dto => dto.Password).StrongPassword();
    }
}

public sealed class RegisterDtoValidator : RegisterDtoValidator<RegisterDto>;

public sealed class RegisterOrganizerDtoValidator : RegisterDtoValidator<RegisterOrganizerDto>
{
    public RegisterOrganizerDtoValidator()
    {
        RuleFor(dto => dto.CompanyName).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Phone)
            .MaximumLength(30)
            .Matches(@"^\+?[0-9\s\-()]{5,30}$").WithMessage("Phone may contain digits, spaces, +, - and parentheses.")
            .When(dto => !string.IsNullOrWhiteSpace(dto.Phone));
    }
}

public sealed class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(dto => dto.Email).NotEmpty().MaximumLength(150);
        RuleFor(dto => dto.Password).NotEmpty().MaximumLength(PasswordRules.MaxLength);
    }
}

public sealed class EmailDtoValidator : AbstractValidator<EmailDto>
{
    public EmailDtoValidator()
    {
        RuleFor(dto => dto.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}

public sealed class ConfirmEmailDtoValidator : AbstractValidator<ConfirmEmailDto>
{
    public ConfirmEmailDtoValidator()
    {
        RuleFor(dto => dto.UserId).GreaterThan(0);
        RuleFor(dto => dto.Token).NotEmpty().MaximumLength(200);
    }
}

public sealed class ResetPasswordDtoValidator : AbstractValidator<ResetPasswordDto>
{
    public ResetPasswordDtoValidator()
    {
        RuleFor(dto => dto.UserId).GreaterThan(0);
        RuleFor(dto => dto.Token).NotEmpty().MaximumLength(200);
        RuleFor(dto => dto.NewPassword).StrongPassword();
    }
}

public sealed class ChangePasswordDtoValidator : AbstractValidator<ChangePasswordDto>
{
    public ChangePasswordDtoValidator()
    {
        RuleFor(dto => dto.CurrentPassword).NotEmpty().MaximumLength(PasswordRules.MaxLength);
        RuleFor(dto => dto.NewPassword).StrongPassword()
            .NotEqual(dto => dto.CurrentPassword).WithMessage("The new password must differ from the current one.");
    }
}
