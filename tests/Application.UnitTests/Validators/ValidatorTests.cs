using Application.DTOs;
using Application.DTOs.Auth;
using Application.UnitTests.Fakes;
using Application.Validators;

namespace Application.UnitTests.Validators;

public class ValidatorTests
{
    private readonly FakeTimeProvider clock = new();

    [Theory]
    [InlineData("short1!")]       // too short
    [InlineData("alllower1!")]    // no uppercase
    [InlineData("ALLUPPER1!")]    // no lowercase
    [InlineData("NoDigits!!")]    // no digit
    [InlineData("NoSymbol123")]   // no symbol
    public void Register_RejectsWeakPasswords(string password)
    {
        var result = new RegisterDtoValidator().Validate(new RegisterDto { FullName = "Alice", Email = "alice@example.com", Password = password });

        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegisterDto.Password));
    }

    [Fact]
    public void Register_AcceptsStrongPassword()
    {
        var result = new RegisterDtoValidator().Validate(new RegisterDto { FullName = "Alice", Email = "alice@example.com", Password = "Str0ng!Pass" });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateEvent_RejectsPastStart_EndBeforeStart_AndMissingCategories()
    {
        var result = new CreateEventDtoValidator(clock).Validate(new CreateEventDto
        {
            Title = "Party",
            StartDate = clock.UtcNow.AddDays(-1),
            EndDate = clock.UtcNow.AddDays(-2),
            VenueId = 1
        });

        var invalid = result.Errors.Select(error => error.PropertyName).ToHashSet();
        Assert.Contains(nameof(CreateEventDto.StartDate), invalid);
        Assert.Contains(nameof(CreateEventDto.EndDate), invalid);
        Assert.Contains(nameof(CreateEventDto.CategoryIds), invalid);
    }

    [Fact]
    public void CreateOrder_RejectsMoreThanFiveTicketsInTotal()
    {
        var result = new CreateOrderDtoValidator().Validate(new CreateOrderDto
        {
            Items = [new CreateOrderItemDto { TicketTypeId = 1, Quantity = 3 }, new CreateOrderItemDto { TicketTypeId = 2, Quantity = 3 }]
        });

        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("date", "asc", 1, 20, true)]
    [InlineData("price", "DESC", 2, 100, true)]
    [InlineData("popularity", "asc", 1, 20, false)]
    [InlineData("date", "up", 1, 20, false)]
    [InlineData("date", "asc", 0, 20, false)]
    [InlineData("date", "asc", 1, 101, false)]
    public void EventQuery_ValidatesSortingAndPaging(string sortBy, string sortDir, int page, int pageSize, bool expected)
    {
        var result = new EventQueryParametersValidator().Validate(new EventQueryParameters
        {
            SortBy = sortBy, SortDir = sortDir, Page = page, PageSize = pageSize
        });

        Assert.Equal(expected, result.IsValid);
    }
}
