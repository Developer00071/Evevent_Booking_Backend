using System.Linq.Expressions;
using Application.DTOs;
using Domain.Entities;

namespace Infrastructure.Queries;

/// <summary>
/// Entity-to-DTO projections translated to SQL by EF Core: only the needed columns are selected
/// and related data is loaded in the same query (no N+1).
/// </summary>
public static class Projections
{
    public static readonly Expression<Func<Venue, VenueDto>> Venue = venue => new VenueDto
    {
        Id = venue.Id,
        Name = venue.Name,
        Address = venue.Address,
        City = venue.City,
        Capacity = venue.Capacity
    };

    public static readonly Expression<Func<Organizer, OrganizerDto>> Organizer = organizer => new OrganizerDto
    {
        Id = organizer.Id,
        CompanyName = organizer.CompanyName,
        ContactEmail = organizer.ContactEmail,
        Phone = organizer.Phone
    };

    public static readonly Expression<Func<Category, CategoryDto>> Category = category => new CategoryDto
    {
        Id = category.Id,
        Name = category.Name
    };

    public static readonly Expression<Func<Attendee, AttendeeDto>> Attendee = attendee => new AttendeeDto
    {
        Id = attendee.Id,
        FullName = attendee.FullName,
        Email = attendee.Email,
        RegisteredAt = attendee.RegisteredAt
    };

    public static readonly Expression<Func<Event, EventDto>> EventSummary = eventEntity => new EventDto
    {
        Id = eventEntity.Id,
        Title = eventEntity.Title,
        StartDate = eventEntity.StartDate,
        City = eventEntity.Venue.City,
        Status = eventEntity.Status,
        MinPrice = eventEntity.TicketTypes.Min(ticketType => (decimal?)ticketType.Price)
    };

    public static readonly Expression<Func<Event, EventDetailsDto>> EventDetails = eventEntity => new EventDetailsDto
    {
        Id = eventEntity.Id,
        Title = eventEntity.Title,
        Description = eventEntity.Description,
        StartDate = eventEntity.StartDate,
        EndDate = eventEntity.EndDate,
        Status = eventEntity.Status,
        Venue = new VenueDto
        {
            Id = eventEntity.Venue.Id,
            Name = eventEntity.Venue.Name,
            Address = eventEntity.Venue.Address,
            City = eventEntity.Venue.City,
            Capacity = eventEntity.Venue.Capacity
        },
        OrganizerId = eventEntity.OrganizerId,
        OrganizerName = eventEntity.Organizer.CompanyName,
        Categories = eventEntity.Categories
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDto { Id = category.Id, Name = category.Name })
            .ToList(),
        TicketTypes = eventEntity.TicketTypes
            .OrderBy(ticketType => ticketType.Price)
            .ThenBy(ticketType => ticketType.Id)
            .Select(ticketType => new TicketTypeDto
            {
                Id = ticketType.Id,
                Name = ticketType.Name,
                Price = ticketType.Price,
                Quantity = ticketType.Quantity,
                SoldCount = ticketType.SoldCount,
                Available = ticketType.Quantity - ticketType.SoldCount
            })
            .ToList(),
        AverageRating = eventEntity.Reviews.Average(review => (double?)review.Rating) ?? 0,
        ReviewsCount = eventEntity.Reviews.Count
    };

    public static readonly Expression<Func<Ticket, TicketDto>> Ticket = ticket => new TicketDto
    {
        Code = ticket.Code,
        EventTitle = ticket.TicketType.Event.Title,
        TicketTypeName = ticket.TicketType.Name,
        Price = ticket.Price,
        IsCheckedIn = ticket.IsCheckedIn
    };

    public static readonly Expression<Func<Order, OrderDto>> Order = order => new OrderDto
    {
        Id = order.Id,
        AttendeeId = order.AttendeeId,
        Status = order.Status,
        TotalAmount = order.TotalAmount,
        CreatedAt = order.CreatedAt,
        Tickets = order.Tickets
            .OrderBy(ticket => ticket.Id)
            .Select(ticket => new TicketDto
            {
                Code = ticket.Code,
                EventTitle = ticket.TicketType.Event.Title,
                TicketTypeName = ticket.TicketType.Name,
                Price = ticket.Price,
                IsCheckedIn = ticket.IsCheckedIn
            })
            .ToList()
    };

    public static readonly Expression<Func<Review, ReviewDto>> Review = review => new ReviewDto
    {
        Id = review.Id,
        AttendeeId = review.AttendeeId,
        AttendeeName = review.Attendee.FullName,
        Rating = review.Rating,
        Comment = review.Comment,
        CreatedAt = review.CreatedAt
    };
}
