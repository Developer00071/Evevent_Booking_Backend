using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateOrganizerDtoValidator : AbstractValidator<CreateOrganizerDto>
{
    public CreateOrganizerDtoValidator()
    {
        RuleFor(dto => dto.CompanyName).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.ContactEmail).NotEmpty().EmailAddress().MaximumLength(150);
        RuleFor(dto => dto.Phone)
            .MaximumLength(30)
            .Matches(@"^\+?[0-9\s\-()]{5,30}$").WithMessage("Phone may contain digits, spaces, +, - and parentheses.")
            .When(dto => !string.IsNullOrWhiteSpace(dto.Phone));
    }
}
