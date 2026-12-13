using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Enums;

namespace Application.Services;

public class TicketService(
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ITicketService
{
    public async Task<TicketDto> GetAsync(Guid code, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByCodeWithDetailsAsync(code, cancellationToken)
            ?? throw NotFoundException.For("Ticket");

        // The owner, the event organizer (at the entrance) and admins can see a ticket.
        if (ticket.AttendeeId != currentUser.AttendeeId && !currentUser.CanManageEvent(ticket.TicketType.Event.OrganizerId))
        {
            throw new ForbiddenException();
        }

        return new TicketDto
        {
            Code = ticket.Code,
            EventTitle = ticket.TicketType.Event.Title,
            TicketTypeName = ticket.TicketType.Name,
            Price = ticket.Price,
            IsCheckedIn = ticket.IsCheckedIn
        };
    }

    public async Task CheckInAsync(Guid code, CancellationToken cancellationToken = default)
    {
        var ticket = await ticketRepository.GetByCodeWithDetailsAsync(code, cancellationToken)
            ?? throw NotFoundException.For("Ticket");
        var eventEntity = ticket.TicketType.Event;
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (ticket.Order.Status != OrderStatus.Paid)
        {
            throw new ConflictException("Only paid tickets can be checked in.");
        }
        if (ticket.IsCheckedIn)
        {
            throw new ConflictException("Ticket was already checked in.");
        }
        if (now < eventEntity.StartDate - BookingRules.CheckInOpensBefore)
        {
            throw new ConflictException("Check-in opens two hours before the event.");
        }
        if (now > eventEntity.EndDate)
        {
            throw new ConflictException("The event has already ended.");
        }

        ticket.IsCheckedIn = true;
        ticket.CheckedInAt = now;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
