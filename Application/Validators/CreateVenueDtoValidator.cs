using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateVenueDtoValidator : AbstractValidator<CreateVenueDto>
{
    public CreateVenueDtoValidator()
    {
        RuleFor(dto => dto.Name).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Address).NotEmpty().MaximumLength(200);
        RuleFor(dto => dto.City).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Capacity).InclusiveBetween(1, 1_000_000);
    }
}
