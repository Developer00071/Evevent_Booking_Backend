using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface ITicketRepository
{
    Task<TicketDto?> GetDtoByCodeAsync(Guid code, CancellationToken cancellationToken);
    Task<PagedResponse<TicketDto>> GetByAttendeePagedAsync(int attendeeId, PageRequest pageRequest, CancellationToken cancellationToken);

    /// <summary>Tracked ticket with its order and ticket type (and event).</summary>
    Task<Ticket?> GetByCodeWithDetailsAsync(Guid code, CancellationToken cancellationToken);

    /// <summary>Number of tickets the attendee holds for the event in pending or paid orders.</summary>
    Task<int> CountActiveAsync(int attendeeId, int eventId, CancellationToken cancellationToken);

    /// <summary>True when the attendee has a paid, checked-in ticket for the event.</summary>
    Task<bool> HasCheckedInTicketAsync(int attendeeId, int eventId, CancellationToken cancellationToken);
}
