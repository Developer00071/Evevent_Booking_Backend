using System.Net;
using System.Net.Http.Json;
using Application.Common;
using Application.DTOs;
using Domain.Enums;
using WebApi.IntegrationTests.Infrastructure;

namespace WebApi.IntegrationTests;

public class AuthorizationTests(ApiFactory factory) : ApiTestBase(factory)
{
    [Fact]
    public async Task PublicCatalog_IsAvailableWithoutSignIn()
    {
        var response = await CreateClient().GetAsync("/api/events?pageSize=5", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = (await ReadAsync<PagedResponse<EventDto>>(response)).Data!;
        Assert.NotEmpty(page.Items);
        Assert.All(page.Items, item => Assert.Equal(EventStatus.Published, item.Status));
    }

    [Fact]
    public async Task Attendee_CannotUseAdminEndpoints()
    {
        var client = await CreateClientAsync("bob@example.com");

        var response = await client.GetAsync("/api/attendees", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanUseAdminEndpoints()
    {
        var client = await CreateClientAsync("admin@eventbooking.local");

        var response = await client.GetAsync("/api/attendees", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Attendee_BuysAndPaysTicket_AndOtherAttendeeCannotSeeTheOrder()
    {
        var alice = await CreateClientAsync("alice@example.com");
        var catalog = (await ReadAsync<PagedResponse<EventDto>>(await alice.GetAsync("/api/events?sortBy=date", Ct))).Data!;
        var upcoming = catalog.Items.First(item => item.StartDate > DateTime.UtcNow);
        var details = (await ReadAsync<EventDetailsDto>(await alice.GetAsync($"/api/events/{upcoming.Id}", Ct))).Data!;
        var ticketType = details.TicketTypes.First(type => type.Available > 0);

        var create = await alice.PostAsJsonAsync("/api/orders",
            new CreateOrderDto { Items = [new CreateOrderItemDto { TicketTypeId = ticketType.Id, Quantity = 1 }] }, Ct);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var order = (await ReadAsync<OrderDto>(create)).Data!;
        Assert.Equal(OrderStatus.Pending, order.Status);

        var pay = await alice.PostAsync($"/api/orders/{order.Id}/pay", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, pay.StatusCode);
        Assert.NotNull(Factory.Emails.LastTo("alice@example.com", "order"));

        var bob = await CreateClientAsync("bob@example.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.GetAsync($"/api/orders/{order.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await bob.PostAsync($"/api/orders/{order.Id}/cancel", null, Ct)).StatusCode);

        var own = (await ReadAsync<OrderDto>(await alice.GetAsync($"/api/orders/{order.Id}", Ct))).Data!;
        Assert.Equal(OrderStatus.Paid, own.Status);
    }

    [Fact]
    public async Task Organizer_CreatesAndPublishesEvent_ButCannotTouchOtherOrganizersEvents()
    {
        var skyline = await CreateClientAsync("contact@skyline-events.example");
        var create = await skyline.PostAsJsonAsync("/api/events", new CreateEventDto
        {
            Title = $"Integration Fest {Guid.NewGuid():N}"[..40],
            StartDate = DateTime.UtcNow.AddDays(40),
            EndDate = DateTime.UtcNow.AddDays(40).AddHours(4),
            VenueId = 1,
            CategoryIds = [1]
        }, Ct);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var created = (await ReadAsync<EventDto>(create)).Data!;

        // A draft is invisible to the public
        Assert.Equal(HttpStatusCode.NotFound, (await CreateClient().GetAsync($"/api/events/{created.Id}", Ct)).StatusCode);

        // Another organizer cannot change it
        var techWorld = await CreateClientAsync("hello@techworld.example");
        var foreign = await techWorld.PostAsJsonAsync($"/api/events/{created.Id}/ticket-types",
            new CreateTicketTypeDto { Name = "Hack", Price = 1, Quantity = 1 }, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);

        // The owner adds tickets and publishes it; it appears in the public catalog
        var ticketType = await skyline.PostAsJsonAsync($"/api/events/{created.Id}/ticket-types",
            new CreateTicketTypeDto { Name = "General", Price = 20, Quantity = 100 }, Ct);
        Assert.Equal(HttpStatusCode.Created, ticketType.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await skyline.PostAsync($"/api/events/{created.Id}/publish", null, Ct)).StatusCode);

        var publicDetails = await CreateClient().GetAsync($"/api/events/{created.Id}", Ct);
        Assert.Equal(HttpStatusCode.OK, publicDetails.StatusCode);
    }

    [Fact]
    public async Task TicketQrCode_IsAPng_ForTheOwner_AndForbiddenForOthers()
    {
        var carol = await CreateClientAsync("carol@example.com");
        var tickets = (await ReadAsync<PagedResponse<TicketDto>>(await carol.GetAsync("/api/attendees/3/tickets", Ct))).Data!;
        var code = tickets.Items.First().Code;

        var own = await carol.GetAsync($"/api/tickets/{code}/qr", Ct);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal("image/png", own.Content.Headers.ContentType?.MediaType);
        var png = await own.Content.ReadAsByteArrayAsync(Ct);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]); // PNG signature

        var dave = await CreateClientAsync("dave@example.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await dave.GetAsync($"/api/tickets/{code}/qr", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await CreateClient().GetAsync($"/api/tickets/{code}/qr", Ct)).StatusCode);
    }
}
