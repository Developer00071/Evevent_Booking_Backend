using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateReviewDtoValidator : AbstractValidator<CreateReviewDto>
{
    public CreateReviewDtoValidator()
    {
        RuleFor(dto => dto.AttendeeId).GreaterThan(0);
        RuleFor(dto => dto.Rating).InclusiveBetween(1, 5);
        RuleFor(dto => dto.Comment).MaximumLength(1000);
    }
}
