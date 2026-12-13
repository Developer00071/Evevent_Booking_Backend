using Application.DTOs;
using Domain.Entities;

namespace Application.Mappings;

/// <summary>Maps freshly created entities to DTOs. Read queries project directly to DTOs in the repositories.</summary>
public static class EntityMappings
{
    public static VenueDto ToDto(this Venue venue) => new()
    {
        Id = venue.Id,
        Name = venue.Name,
        Address = venue.Address,
        City = venue.City,
        Capacity = venue.Capacity
    };

    public static OrganizerDto ToDto(this Organizer organizer) => new()
    {
        Id = organizer.Id,
        CompanyName = organizer.CompanyName,
        ContactEmail = organizer.ContactEmail,
        Phone = organizer.Phone
    };

    public static AttendeeDto ToDto(this Attendee attendee) => new()
    {
        Id = attendee.Id,
        FullName = attendee.FullName,
        Email = attendee.Email,
        RegisteredAt = attendee.RegisteredAt
    };

    public static TicketTypeDto ToDto(this TicketType ticketType) => new()
    {
        Id = ticketType.Id,
        Name = ticketType.Name,
        Price = ticketType.Price,
        Quantity = ticketType.Quantity,
        SoldCount = ticketType.SoldCount,
        Available = ticketType.Quantity - ticketType.SoldCount
    };

    public static ReviewDto ToDto(this Review review, string attendeeName) => new()
    {
        Id = review.Id,
        AttendeeId = review.AttendeeId,
        AttendeeName = attendeeName,
        Rating = review.Rating,
        Comment = review.Comment,
        CreatedAt = review.CreatedAt
    };
}
