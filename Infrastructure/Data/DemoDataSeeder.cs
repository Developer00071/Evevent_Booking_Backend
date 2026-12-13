using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Data;

/// <summary>
/// Demo data so the project has something to show right after the first start.
/// Runs only when the database has no organizers and no events yet.
/// Dates are relative to "today", so upcoming events stay in the future.
/// </summary>
public static class DemoDataSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, ILogger logger, CancellationToken cancellationToken = default)
    {
        var hasData = await dbContext.Organizers.AnyAsync(cancellationToken)
            || await dbContext.Events.IgnoreQueryFilters().AnyAsync(cancellationToken);
        if (hasData)
        {
            logger.LogInformation("Demo data seeding skipped: the database already contains data.");
            return;
        }

        var today = DateTime.UtcNow.Date;
        var categories = await dbContext.Categories.ToDictionaryAsync(category => category.Name, cancellationToken);
        var mainHall = await dbContext.Venues.SingleAsync(venue => venue.Id == 1, cancellationToken);
        var cityCenter = await dbContext.Venues.SingleAsync(venue => venue.Id == 2, cancellationToken);

        // ---------- Venues & organizers
        var arena = new Venue { Name = "Riverside Arena", Address = "100 River Road", City = "Chicago", Capacity = 2000 };
        var techHub = new Venue { Name = "Tech Hub", Address = "42 Market Street", City = "San Francisco", Capacity = 400 };

        var skyline = new Organizer { CompanyName = "Skyline Events", ContactEmail = "contact@skyline-events.example", Phone = "+1 212 555 0100" };
        var techWorld = new Organizer { CompanyName = "TechWorld Conferences", ContactEmail = "hello@techworld.example", Phone = "+1 415 555 0142" };
        var artSoul = new Organizer { CompanyName = "Art & Soul Collective", ContactEmail = "info@artsoul.example" };

        // ---------- Events
        Event NewEvent(string title, string description, Venue venue, Organizer organizer, DateTime start, int hours,
            EventStatus status, params string[] categoryNames) => new()
        {
            Title = title,
            Description = description,
            Venue = venue,
            Organizer = organizer,
            StartDate = start,
            EndDate = start.AddHours(hours),
            Status = status,
            Categories = categoryNames.Select(name => categories[name]).ToList()
        };

        var jazz = NewEvent("Summer Jazz Night", "An evening of live jazz with local and international artists.",
            mainHall, skyline, today.AddDays(14).AddHours(19), 4, EventStatus.Published, "Music");
        var aiSummit = NewEvent("AI & Cloud Summit", "Talks and workshops about AI, cloud platforms and modern architecture.",
            techHub, techWorld, today.AddDays(30).AddHours(9), 9, EventStatus.Published, "Technology", "Business");
        var pitchDay = NewEvent("Startup Pitch Day", "Early-stage startups pitch to investors and the community.",
            cityCenter, techWorld, today.AddDays(21).AddHours(10), 6, EventStatus.Published, "Business");
        var artExpo = NewEvent("Modern Art Exhibition", "Contemporary paintings, sculpture and digital art.",
            mainHall, artSoul, today.AddDays(45).AddHours(11), 8, EventStatus.Published, "Art");
        var marathonExpo = NewEvent("City Marathon Expo", "Running gear, nutrition talks and race registration.",
            arena, skyline, today.AddDays(60).AddHours(9), 8, EventStatus.Published, "Sports");
        var rockLegends = NewEvent("Rock Legends Live", "Tribute show of the greatest rock bands. Line-up coming soon.",
            arena, skyline, today.AddDays(90).AddHours(20), 3, EventStatus.Draft, "Music");
        var charityGala = NewEvent("Charity Gala", "Annual charity dinner. Cancelled due to venue renovation.",
            cityCenter, artSoul, today.AddDays(10).AddHours(18), 5, EventStatus.Cancelled, "Business");
        var frontendConf = NewEvent("Frontend Conf", "A one-day conference about React, performance and design systems.",
            techHub, techWorld, today.AddDays(-20).AddHours(9), 8, EventStatus.Published, "Technology");

        TicketType AddTicketType(Event eventEntity, string name, decimal price, int quantity)
        {
            var ticketType = new TicketType { Event = eventEntity, Name = name, Price = price, Quantity = quantity };
            eventEntity.TicketTypes.Add(ticketType);
            return ticketType;
        }

        var jazzStandard = AddTicketType(jazz, "Standard", 45m, 200);
        var jazzVip = AddTicketType(jazz, "VIP", 120m, 50);
        var aiEarly = AddTicketType(aiSummit, "Early Bird", 99m, 100);
        AddTicketType(aiSummit, "Regular", 149m, 250);
        AddTicketType(pitchDay, "Visitor", 0m, 150);
        AddTicketType(pitchDay, "Investor Pass", 250m, 30);
        AddTicketType(artExpo, "General Admission", 25m, 300);
        AddTicketType(marathonExpo, "Day Pass", 15m, 1000);
        AddTicketType(marathonExpo, "Weekend Pass", 25m, 500);
        AddTicketType(rockLegends, "Standard", 70m, 1500);
        AddTicketType(charityGala, "Dinner Seat", 300m, 120);
        var frontendRegular = AddTicketType(frontendConf, "Regular", 79m, 300);

        // ---------- Attendees
        Attendee NewAttendee(string fullName, string email, int registeredDaysAgo) => new()
        {
            FullName = fullName,
            Email = email,
            RegisteredAt = today.AddDays(-registeredDaysAgo)
        };

        var alice = NewAttendee("Alice Johnson", "alice@example.com", 60);
        alice.Profile = new AttendeeProfile { City = "San Francisco", Bio = "Frontend developer and jazz lover." };
        var bob = NewAttendee("Bob Smith", "bob@example.com", 55);
        var carol = NewAttendee("Carol White", "carol@example.com", 40);
        carol.Profile = new AttendeeProfile { City = "Boston", DateOfBirth = new DateTime(1994, 5, 12, 0, 0, 0, DateTimeKind.Utc) };
        var dave = NewAttendee("Dave Brown", "dave@example.com", 25);
        var eve = NewAttendee("Eve Davis", "eve@example.com", 10);

        // ---------- Orders & tickets (sold counts are kept consistent with the tickets)
        Order PaidOrder(Attendee attendee, DateTime createdAt, params (TicketType Type, int Quantity, bool CheckedIn)[] items)
        {
            var order = new Order { Attendee = attendee, CreatedAt = createdAt, PaidAt = createdAt.AddMinutes(5), Status = OrderStatus.Paid };
            foreach (var (type, quantity, checkedIn) in items)
            {
                type.SoldCount += quantity;
                order.TotalAmount += type.Price * quantity;
                for (var index = 0; index < quantity; index++)
                {
                    order.Tickets.Add(new Ticket
                    {
                        TicketType = type,
                        Attendee = attendee,
                        Code = Guid.NewGuid(),
                        Price = type.Price,
                        PurchasedAt = createdAt,
                        IsCheckedIn = checkedIn,
                        CheckedInAt = checkedIn ? type.Event.StartDate.AddMinutes(-30) : null
                    });
                }
            }
            return order;
        }

        var orders = new[]
        {
            PaidOrder(alice, today.AddDays(-35), (frontendRegular, 2, true)),
            PaidOrder(bob, today.AddDays(-33), (frontendRegular, 1, true)),
            PaidOrder(carol, today.AddDays(-30), (frontendRegular, 1, false)),
            PaidOrder(dave, today.AddDays(-3), (jazzStandard, 2, false)),
            PaidOrder(eve, today.AddDays(-2), (jazzVip, 1, false)),
            PaidOrder(alice, today.AddDays(-1), (aiEarly, 1, false))
        };

        var reviews = new[]
        {
            new Review { Event = frontendConf, Attendee = alice, Rating = 5, Comment = "Great talks about performance and design systems!", CreatedAt = today.AddDays(-18) },
            new Review { Event = frontendConf, Attendee = bob, Rating = 4, Comment = "Very useful, but the venue was a bit crowded.", CreatedAt = today.AddDays(-17) }
        };

        dbContext.Venues.AddRange(arena, techHub);
        dbContext.Organizers.AddRange(skyline, techWorld, artSoul);
        dbContext.Events.AddRange(jazz, aiSummit, pitchDay, artExpo, marathonExpo, rockLegends, charityGala, frontendConf);
        dbContext.Attendees.AddRange(alice, bob, carol, dave, eve);
        dbContext.Orders.AddRange(orders);
        dbContext.Reviews.AddRange(reviews);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Demo data seeded: {Events} events, {Attendees} attendees, {Orders} orders.", 8, 5, orders.Length);
    }
}
