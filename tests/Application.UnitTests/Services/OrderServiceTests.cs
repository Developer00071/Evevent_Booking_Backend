using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Services;
using Application.UnitTests.Fakes;
using Domain.Entities;
using Domain.Enums;
using NSubstitute;

namespace Application.UnitTests.Services;

public class OrderServiceTests
{
    private const int AttendeeId = 1;
    private const int EventId = 5;

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly IAttendeeRepository attendees = Substitute.For<IAttendeeRepository>();
    private readonly ITicketTypeRepository ticketTypes = Substitute.For<ITicketTypeRepository>();
    private readonly ITicketRepository tickets = Substitute.For<ITicketRepository>();
    private readonly IEmailService email = Substitute.For<IEmailService>();
    private readonly UnitOfWorkFake unitOfWork = new();
    private readonly PassThroughCache cache = new();
    private readonly FakeTimeProvider clock = new();
    private Order? addedOrder;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public OrderServiceTests()
    {
        attendees.ExistsAsync(AttendeeId, Arg.Any<CancellationToken>()).Returns(true);
        orders.When(repository => repository.Add(Arg.Any<Order>())).Do(call => addedOrder = call.Arg<Order>());
        unitOfWork.OnSave = () =>
        {
            if (addedOrder is { Id: 0 })
            {
                addedOrder.Id = 42;
            }
        };
        orders.GetDtoAsync(42, Arg.Any<CancellationToken>())
            .Returns(call => new OrderDto { Id = 42, AttendeeId = AttendeeId, Status = addedOrder!.Status, TotalAmount = addedOrder.TotalAmount });
    }

    private OrderService CreateService(ICurrentUser? user = null) =>
        new(orders, attendees, ticketTypes, tickets, unitOfWork, cache, user ?? FakeCurrentUser.Attendee(AttendeeId), email, clock);

    private TicketType GivenTicketType(int quantity = 10, int sold = 0, EventStatus status = EventStatus.Published, int startsInDays = 10)
    {
        var eventEntity = new Event { Id = EventId, Title = "Jazz", Status = status, StartDate = clock.UtcNow.AddDays(startsInDays) };
        var ticketType = new TicketType { Id = 10, EventId = EventId, Event = eventEntity, Name = "Standard", Price = 50m, Quantity = quantity, SoldCount = sold };
        ticketTypes.GetByIdsWithEventAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>()).Returns([ticketType]);
        return ticketType;
    }

    private static CreateOrderDto OrderOf(int quantity) => new() { Items = [new CreateOrderItemDto { TicketTypeId = 10, Quantity = quantity }] };

    [Fact]
    public async Task Create_ReservesTickets_CalculatesTotal_AndInvalidatesEventCache()
    {
        var ticketType = GivenTicketType();

        var result = await CreateService().CreateAsync(OrderOf(2), Ct);

        Assert.Equal(42, result.Id);
        Assert.Equal(2, ticketType.SoldCount);
        Assert.NotNull(addedOrder);
        Assert.Equal(OrderStatus.Pending, addedOrder.Status);
        Assert.Equal(100m, addedOrder.TotalAmount);
        Assert.Equal(AttendeeId, addedOrder.AttendeeId);
        Assert.Equal(2, addedOrder.Tickets.Select(ticket => ticket.Code).Distinct().Count());
        Assert.Contains($"event:{EventId}", cache.RemovedTags);
    }

    [Fact]
    public async Task Create_WhenNotEnoughTicketsLeft_ThrowsConflict_AndDoesNotSave()
    {
        var ticketType = GivenTicketType(quantity: 3, sold: 2);

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().CreateAsync(OrderOf(2), Ct));

        Assert.Equal(2, ticketType.SoldCount);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Create_WhenAttendeeWouldExceedLimitPerEvent_ThrowsConflict()
    {
        GivenTicketType();
        tickets.CountActiveAsync(AttendeeId, EventId, Arg.Any<CancellationToken>()).Returns(BookingRules.MaxTicketsPerAttendeePerEvent - 1);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => CreateService().CreateAsync(OrderOf(2), Ct));

        Assert.Contains("at most", exception.Message);
    }

    [Theory]
    [InlineData(EventStatus.Draft, 10)]
    [InlineData(EventStatus.Cancelled, 10)]
    [InlineData(EventStatus.Published, -1)]
    public async Task Create_ForUnpublishedOrStartedEvent_ThrowsConflict(EventStatus status, int startsInDays)
    {
        GivenTicketType(status: status, startsInDays: startsInDays);

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().CreateAsync(OrderOf(1), Ct));
    }

    [Fact]
    public async Task Create_ByOrganizer_ThrowsForbidden()
    {
        GivenTicketType();

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Organizer(3)).CreateAsync(OrderOf(1), Ct));
    }

    [Fact]
    public async Task Pay_ByAnotherAttendee_ThrowsForbidden()
    {
        orders.GetByIdAsync(7, Arg.Any<CancellationToken>())
            .Returns(new Order { Id = 7, AttendeeId = 99, Status = OrderStatus.Pending, CreatedAt = clock.UtcNow });

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService().PayAsync(7, Ct));
    }

    [Fact]
    public async Task Pay_AfterReservationExpired_ThrowsConflict()
    {
        orders.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(new Order
        {
            Id = 7, AttendeeId = AttendeeId, Status = OrderStatus.Pending,
            CreatedAt = clock.UtcNow - BookingRules.ReservationTime - TimeSpan.FromSeconds(1)
        });

        await Assert.ThrowsAsync<ConflictException>(() => CreateService().PayAsync(7, Ct));
    }

    [Fact]
    public async Task Pay_ValidOrder_MarksPaid_AndSendsConfirmationEmail()
    {
        var order = new Order { Id = 7, AttendeeId = AttendeeId, Status = OrderStatus.Pending, CreatedAt = clock.UtcNow.AddMinutes(-5) };
        var paidDto = new OrderDto { Id = 7, AttendeeId = AttendeeId, Status = OrderStatus.Paid };
        orders.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(order);
        orders.GetDtoAsync(7, Arg.Any<CancellationToken>()).Returns(paidDto);
        attendees.GetByIdAsync(AttendeeId, Arg.Any<CancellationToken>())
            .Returns(new Attendee { Id = AttendeeId, FullName = "Alice", Email = "alice@example.com" });

        await CreateService().PayAsync(7, Ct);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(clock.UtcNow, order.PaidAt);
        await email.Received(1).SendOrderConfirmationAsync("alice@example.com", "Alice", paidDto, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cancel_PendingOrder_ReleasesTickets()
    {
        var ticketType = new TicketType { Id = 10, EventId = EventId, Quantity = 10, SoldCount = 3 };
        var order = new Order
        {
            Id = 7, AttendeeId = AttendeeId, Status = OrderStatus.Pending,
            Tickets = [new Ticket { TicketType = ticketType }, new Ticket { TicketType = ticketType }]
        };
        orders.GetWithTicketsAsync(7, Arg.Any<CancellationToken>()).Returns(order);

        await CreateService().CancelAsync(7, Ct);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Equal(1, ticketType.SoldCount);
        Assert.Contains($"event:{EventId}", cache.RemovedTags);
    }

    [Fact]
    public async Task ExpireOverdue_ExpiresOldPendingOrders_AndReleasesTheirTickets()
    {
        var ticketType = new TicketType { Id = 10, EventId = EventId, Quantity = 10, SoldCount = 1 };
        var overdue = new Order { Id = 8, Status = OrderStatus.Pending, Tickets = [new Ticket { TicketType = ticketType }] };
        orders.GetPendingCreatedBeforeAsync(clock.UtcNow - BookingRules.ReservationTime, Arg.Any<CancellationToken>()).Returns([overdue]);

        var expired = await CreateService().ExpireOverdueAsync(Ct);

        Assert.Equal(1, expired);
        Assert.Equal(OrderStatus.Expired, overdue.Status);
        Assert.Equal(0, ticketType.SoldCount);
    }
}
