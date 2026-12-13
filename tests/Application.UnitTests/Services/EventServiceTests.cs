using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.DTOs;
using Application.Exceptions;
using Application.Services;
using Application.UnitTests.Fakes;
using Domain.Entities;
using Domain.Enums;
using NSubstitute;

namespace Application.UnitTests.Services;

public class EventServiceTests
{
    private const int OwnOrganizerId = 3;

    private readonly IEventRepository events = Substitute.For<IEventRepository>();
    private readonly IVenueRepository venues = Substitute.For<IVenueRepository>();
    private readonly IOrganizerRepository organizers = Substitute.For<IOrganizerRepository>();
    private readonly ICategoryRepository categories = Substitute.For<ICategoryRepository>();
    private readonly ITicketTypeRepository ticketTypes = Substitute.For<ITicketTypeRepository>();
    private readonly IReviewRepository reviews = Substitute.For<IReviewRepository>();
    private readonly ITicketRepository tickets = Substitute.For<ITicketRepository>();
    private readonly IAttendeeRepository attendees = Substitute.For<IAttendeeRepository>();
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly IEmailService email = Substitute.For<IEmailService>();
    private readonly UnitOfWorkFake unitOfWork = new();
    private readonly PassThroughCache cache = new();
    private readonly FakeTimeProvider clock = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private EventService CreateService(ICurrentUser user) => new(
        events, venues, organizers, categories, ticketTypes, reviews, tickets, attendees, orders,
        unitOfWork, cache, user, email, clock);

    private Event GivenEvent(int organizerId = OwnOrganizerId, EventStatus status = EventStatus.Draft)
    {
        var eventEntity = new Event
        {
            Id = 9, Title = "Rock Night", OrganizerId = organizerId, Status = status,
            StartDate = clock.UtcNow.AddDays(30), EndDate = clock.UtcNow.AddDays(30).AddHours(3)
        };
        events.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(eventEntity);
        events.GetWithTicketTypesAsync(9, Arg.Any<CancellationToken>()).Returns(eventEntity);
        events.GetWithCategoriesAsync(9, Arg.Any<CancellationToken>()).Returns(eventEntity);
        return eventEntity;
    }

    [Fact]
    public async Task Publish_EventOfAnotherOrganizer_ThrowsForbidden()
    {
        GivenEvent(organizerId: 99);

        await Assert.ThrowsAsync<ForbiddenException>(() => CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).PublishAsync(9, Ct));
    }

    [Fact]
    public async Task Publish_WithoutTicketTypes_ThrowsConflict()
    {
        GivenEvent();

        await Assert.ThrowsAsync<ConflictException>(() => CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).PublishAsync(9, Ct));
    }

    [Fact]
    public async Task Publish_OwnDraftWithTicketTypes_PublishesAndInvalidatesCatalog()
    {
        var eventEntity = GivenEvent();
        eventEntity.TicketTypes.Add(new TicketType { Name = "GA", Quantity = 10 });

        await CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).PublishAsync(9, Ct);

        Assert.Equal(EventStatus.Published, eventEntity.Status);
        Assert.Contains("events:catalog", cache.RemovedTags);
        Assert.Contains("event:9", cache.RemovedTags);
    }

    [Fact]
    public async Task Admin_CanManageAnyEvent()
    {
        var eventEntity = GivenEvent(organizerId: 99);
        eventEntity.TicketTypes.Add(new TicketType { Name = "GA", Quantity = 10 });

        await CreateService(FakeCurrentUser.Admin()).PublishAsync(9, Ct);

        Assert.Equal(EventStatus.Published, eventEntity.Status);
    }

    [Fact]
    public async Task GetDetails_OfDraft_IsHiddenFromOthers_ButVisibleToOwner()
    {
        events.GetDetailsAsync(9, Arg.Any<CancellationToken>())
            .Returns(new EventDetailsDto { Id = 9, OrganizerId = OwnOrganizerId, Status = EventStatus.Draft });

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService(FakeCurrentUser.Anonymous).GetDetailsAsync(9, Ct));
        await Assert.ThrowsAsync<NotFoundException>(() => CreateService(FakeCurrentUser.Organizer(99)).GetDetailsAsync(9, Ct));
        var details = await CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).GetDetailsAsync(9, Ct);
        Assert.Equal(9, details.Id);
    }

    [Fact]
    public async Task Create_ByOrganizer_AlwaysUsesOwnOrganizerId()
    {
        Event? created = null;
        events.When(repository => repository.Add(Arg.Any<Event>())).Do(call => created = call.Arg<Event>());
        venues.ExistsAsync(1, Arg.Any<CancellationToken>()).Returns(true);
        organizers.ExistsAsync(OwnOrganizerId, Arg.Any<CancellationToken>()).Returns(true);
        categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>()).Returns([new Category { Id = 1, Name = "Music" }]);
        events.GetSummaryAsync(Arg.Any<int>(), Arg.Any<CancellationToken>()).Returns(new EventDto { Id = 1 });

        await CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).CreateAsync(new CreateEventDto
        {
            Title = "My event", StartDate = clock.UtcNow.AddDays(5), EndDate = clock.UtcNow.AddDays(5).AddHours(2),
            VenueId = 1, OrganizerId = 99, CategoryIds = [1]
        }, Ct);

        Assert.NotNull(created);
        Assert.Equal(OwnOrganizerId, created.OrganizerId);
        Assert.Equal(EventStatus.Draft, created.Status);
    }

    [Fact]
    public async Task Cancel_CancelsActiveOrders_ReleasesTickets_AndNotifiesBuyers()
    {
        var eventEntity = GivenEvent(status: EventStatus.Published);
        var ticketType = new TicketType { EventId = 9, Quantity = 10, SoldCount = 3 };
        var paid = new Order
        {
            Id = 1, Status = OrderStatus.Paid, TotalAmount = 80m,
            Attendee = new Attendee { Email = "alice@example.com", FullName = "Alice" },
            Tickets = [new Ticket { TicketType = ticketType }, new Ticket { TicketType = ticketType }]
        };
        var pending = new Order
        {
            Id = 2, Status = OrderStatus.Pending, TotalAmount = 40m,
            Attendee = new Attendee { Email = "bob@example.com", FullName = "Bob" },
            Tickets = [new Ticket { TicketType = ticketType }]
        };
        orders.GetActiveForEventAsync(9, Arg.Any<CancellationToken>()).Returns([paid, pending]);

        await CreateService(FakeCurrentUser.Organizer(OwnOrganizerId)).CancelAsync(9, Ct);

        Assert.Equal(EventStatus.Cancelled, eventEntity.Status);
        Assert.All(new[] { paid, pending }, order => Assert.Equal(OrderStatus.Cancelled, order.Status));
        Assert.Equal(0, ticketType.SoldCount);
        await email.Received(1).SendEventCancelledAsync("alice@example.com", "Alice", "Rock Night", eventEntity.StartDate, 1, 80m, Arg.Any<CancellationToken>());
        await email.Received(1).SendEventCancelledAsync("bob@example.com", "Bob", "Rock Night", eventEntity.StartDate, 2, 0m, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AddReview_WithoutCheckedInTicket_ThrowsConflict()
    {
        var eventEntity = GivenEvent(status: EventStatus.Published);
        eventEntity.EndDate = clock.UtcNow.AddDays(-1);
        attendees.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(new Attendee { Id = 1, FullName = "Alice" });

        await Assert.ThrowsAsync<ConflictException>(() => CreateService(FakeCurrentUser.Attendee(1))
            .AddReviewAsync(9, new CreateReviewDto { Rating = 5 }, Ct));
    }
}
