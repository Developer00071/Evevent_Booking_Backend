using Application.Abstractions.Media;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;

namespace Application.Services;

public class TicketService(
    ITicketRepository ticketRepository,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IQrCodeGenerator qrCodeGenerator,
    TimeProvider timeProvider) : ITicketService
{
    public async Task<TicketDto> GetAsync(Guid code, CancellationToken cancellationToken = default)
    {
        var ticket = await GetAccessibleTicketAsync(code, cancellationToken);
        return new TicketDto
        {
            Code = ticket.Code,
            EventTitle = ticket.TicketType.Event.Title,
            TicketTypeName = ticket.TicketType.Name,
            Price = ticket.Price,
            IsCheckedIn = ticket.IsCheckedIn
        };
    }

    public async Task<byte[]> GetQrCodeAsync(Guid code, CancellationToken cancellationToken = default)
    {
        var ticket = await GetAccessibleTicketAsync(code, cancellationToken);
        return qrCodeGenerator.GeneratePng(ticket.Code.ToString());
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

    /// <summary>The owner, the event organizer (at the entrance) and admins can see a ticket.</summary>
    private async Task<Ticket> GetAccessibleTicketAsync(Guid code, CancellationToken cancellationToken)
    {
        var ticket = await ticketRepository.GetByCodeWithDetailsAsync(code, cancellationToken)
            ?? throw NotFoundException.For("Ticket");
        if (ticket.AttendeeId != currentUser.AttendeeId && !currentUser.CanManageEvent(ticket.TicketType.Event.OrganizerId))
        {
            throw new ForbiddenException();
        }

        return ticket;
    }
}
