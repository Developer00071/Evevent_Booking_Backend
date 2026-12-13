using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateAttendeeDtoValidator : AbstractValidator<CreateAttendeeDto>
{
    public CreateAttendeeDtoValidator()
    {
        RuleFor(dto => dto.FullName).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Email).NotEmpty().EmailAddress().MaximumLength(150);
    }
}
