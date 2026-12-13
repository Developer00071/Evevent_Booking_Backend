using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TicketRepository(AppDbContext dbContext) : ITicketRepository
{
    public Task<TicketDto?> GetDtoByCodeAsync(Guid code, CancellationToken cancellationToken) =>
        dbContext.Tickets.AsNoTracking()
            .Where(ticket => ticket.Code == code)
            .Select(Projections.Ticket)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResponse<TicketDto>> GetByAttendeePagedAsync(int attendeeId, PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Tickets.AsNoTracking()
            .Where(ticket => ticket.AttendeeId == attendeeId)
            .OrderByDescending(ticket => ticket.PurchasedAt).ThenByDescending(ticket => ticket.Id)
            .Select(Projections.Ticket)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<Ticket?> GetByCodeWithDetailsAsync(Guid code, CancellationToken cancellationToken) =>
        dbContext.Tickets
            .Include(ticket => ticket.Order)
            .Include(ticket => ticket.TicketType).ThenInclude(ticketType => ticketType.Event)
            .FirstOrDefaultAsync(ticket => ticket.Code == code, cancellationToken);

    public Task<int> CountActiveAsync(int attendeeId, int eventId, CancellationToken cancellationToken) =>
        dbContext.Tickets.CountAsync(ticket =>
            ticket.AttendeeId == attendeeId &&
            ticket.TicketType.EventId == eventId &&
            (ticket.Order.Status == OrderStatus.Pending || ticket.Order.Status == OrderStatus.Paid), cancellationToken);

    public Task<bool> HasCheckedInTicketAsync(int attendeeId, int eventId, CancellationToken cancellationToken) =>
        dbContext.Tickets.AnyAsync(ticket =>
            ticket.AttendeeId == attendeeId &&
            ticket.TicketType.EventId == eventId &&
            ticket.IsCheckedIn &&
            ticket.Order.Status == OrderStatus.Paid, cancellationToken);
}
