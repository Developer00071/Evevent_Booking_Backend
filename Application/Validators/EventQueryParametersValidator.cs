using Application.DTOs;
using FluentValidation;

namespace Application.Validators;

public sealed class EventQueryParametersValidator : PageRequestValidator<EventQueryParameters>
{
    private static readonly string[] SortFields = ["date", "price", "title"];
    private static readonly string[] SortDirections = ["asc", "desc"];

    public EventQueryParametersValidator()
    {
        RuleFor(query => query.SortBy)
            .Must(value => SortFields.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage("sortBy must be date, price or title.");
        RuleFor(query => query.SortDir)
            .Must(value => SortDirections.Contains(value, StringComparer.OrdinalIgnoreCase))
            .WithMessage("sortDir must be asc or desc.");
        RuleFor(query => query.DateTo)
            .GreaterThanOrEqualTo(query => query.DateFrom)
            .When(query => query.DateFrom.HasValue && query.DateTo.HasValue)
            .WithMessage("dateTo must be later than dateFrom.");
        RuleFor(query => query.MaxPrice).GreaterThanOrEqualTo(0).When(query => query.MaxPrice.HasValue);
        RuleFor(query => query.CategoryId).GreaterThan(0).When(query => query.CategoryId.HasValue);
        RuleFor(query => query.City).MaximumLength(100);
        RuleFor(query => query.Search).MaximumLength(100);
    }
}
