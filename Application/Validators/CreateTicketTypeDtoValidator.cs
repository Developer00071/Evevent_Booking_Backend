using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateTicketTypeDtoValidator : AbstractValidator<CreateTicketTypeDto>
{
    public CreateTicketTypeDtoValidator()
    {
        RuleFor(dto => dto.Name).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Price).InclusiveBetween(0, 99_999_999.99m).PrecisionScale(10, 2, ignoreTrailingZeros: true);
        RuleFor(dto => dto.Quantity).InclusiveBetween(1, 1_000_000);
    }
}
