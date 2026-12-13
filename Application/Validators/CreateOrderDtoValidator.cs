using Application.Common;
using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class CreateOrderDtoValidator : AbstractValidator<CreateOrderDto>
{
    public CreateOrderDtoValidator()
    {
        RuleFor(dto => dto.AttendeeId).GreaterThan(0);
        RuleFor(dto => dto.Items).NotEmpty().WithMessage("At least one order item is required.");
        RuleForEach(dto => dto.Items).ChildRules(item =>
        {
            item.RuleFor(line => line.TicketTypeId).GreaterThan(0);
            item.RuleFor(line => line.Quantity).InclusiveBetween(1, BookingRules.MaxTicketsPerAttendeePerEvent);
        });
        RuleFor(dto => dto.Items)
            .Must(items => items.Sum(item => item.Quantity) <= BookingRules.MaxTicketsPerAttendeePerEvent)
            .When(dto => dto.Items.Count > 0)
            .WithMessage($"An order can contain at most {BookingRules.MaxTicketsPerAttendeePerEvent} tickets.");
    }
}
