using Application.Common;
using FluentValidation;

namespace Application.Validators;

/// <summary>Paging rules shared by every list endpoint.</summary>
public class PageRequestValidator<T> : AbstractValidator<T> where T : PageRequest
{
    public PageRequestValidator()
    {
        RuleFor(request => request.Page).GreaterThanOrEqualTo(1);
        RuleFor(request => request.PageSize).InclusiveBetween(1, PageRequest.MaxPageSize);
    }
}

public sealed class PageRequestValidator : PageRequestValidator<PageRequest>;
