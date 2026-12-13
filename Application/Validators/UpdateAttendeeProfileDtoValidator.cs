using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class UpdateAttendeeProfileDtoValidator : AbstractValidator<UpdateAttendeeProfileDto>
{
    public UpdateAttendeeProfileDtoValidator(TimeProvider timeProvider)
    {
        RuleFor(dto => dto.City).MaximumLength(100);
        RuleFor(dto => dto.Bio).MaximumLength(1000);
        RuleFor(dto => dto.DateOfBirth)
            .Must(date => date!.Value < timeProvider.GetUtcNow().UtcDateTime && date.Value.Year >= 1900)
            .When(dto => dto.DateOfBirth.HasValue)
            .WithMessage("Date of birth must be in the past.");
    }
}
