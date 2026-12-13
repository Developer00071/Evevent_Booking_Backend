using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

/// <summary>Rules shared by create and update of an event.</summary>
public abstract class EventDtoValidator<T> : AbstractValidator<T> where T : CreateEventDto
{
    protected EventDtoValidator(TimeProvider timeProvider)
    {
        RuleFor(dto => dto.Title).NotEmpty().MaximumLength(100);
        RuleFor(dto => dto.Description).MaximumLength(2000);
        RuleFor(dto => dto.StartDate)
            .Must(date => date > timeProvider.GetUtcNow().UtcDateTime)
            .WithMessage("StartDate must be in the future.");
        RuleFor(dto => dto.EndDate)
            .GreaterThan(dto => dto.StartDate)
            .WithMessage("EndDate must be later than StartDate.");
        RuleFor(dto => dto.VenueId).GreaterThan(0);
        RuleFor(dto => dto.OrganizerId).GreaterThan(0).When(dto => dto.OrganizerId.HasValue);
        RuleFor(dto => dto.CategoryIds).NotEmpty().WithMessage("At least one category is required.");
        RuleForEach(dto => dto.CategoryIds).GreaterThan(0);
    }
}

public sealed class CreateEventDtoValidator(TimeProvider timeProvider) : EventDtoValidator<CreateEventDto>(timeProvider);

public sealed class UpdateEventDtoValidator(TimeProvider timeProvider) : EventDtoValidator<UpdateEventDto>(timeProvider);
