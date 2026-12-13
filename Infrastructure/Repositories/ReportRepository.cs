using Application.Abstractions.Persistence;
using Application.DTOs;
using Domain.Enums;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReportRepository(AppDbContext dbContext) : IReportRepository
{
    public async Task<List<TicketTypeSalesDto>> GetEventSalesAsync(int eventId, CancellationToken cancellationToken)
    {
        // One query: every ticket type of the event with aggregates over its paid tickets.
        var rows = await dbContext.TicketTypes.AsNoTracking()
            .Where(ticketType => ticketType.EventId == eventId)
            .OrderBy(ticketType => ticketType.Id)
            .Select(ticketType => new
            {
                ticketType.Id,
                ticketType.Name,
                ticketType.Quantity,
                Sold = ticketType.Tickets.Count(ticket => ticket.Order.Status == OrderStatus.Paid),
                Revenue = ticketType.Tickets.Where(ticket => ticket.Order.Status == OrderStatus.Paid).Sum(ticket => (decimal?)ticket.Price) ?? 0,
                CheckedIn = ticketType.Tickets.Count(ticket => ticket.Order.Status == OrderStatus.Paid && ticket.IsCheckedIn)
            })
            .ToListAsync(cancellationToken);

        return rows.Select(row => new TicketTypeSalesDto
        {
            TicketTypeId = row.Id,
            TicketTypeName = row.Name,
            TicketsSold = row.Sold,
            Revenue = row.Revenue,
            OccupancyPercentage = row.Quantity == 0 ? 0 : Math.Round((decimal)row.Sold * 100 / row.Quantity, 2),
            CheckInPercentage = row.Sold == 0 ? 0 : Math.Round((decimal)row.CheckedIn * 100 / row.Sold, 2)
        }).ToList();
    }

    public Task<List<TopEventDto>> GetTopEventsAsync(int count, CancellationToken cancellationToken) =>
        dbContext.Tickets.AsNoTracking()
            .Where(ticket => ticket.Order.Status == OrderStatus.Paid)
            .GroupBy(ticket => new { ticket.TicketType.EventId, ticket.TicketType.Event.Title })
            .Select(group => new TopEventDto
            {
                EventId = group.Key.EventId,
                Title = group.Key.Title,
                Revenue = group.Sum(ticket => ticket.Price)
            })
            .OrderByDescending(topEvent => topEvent.Revenue)
            .ThenBy(topEvent => topEvent.EventId)
            .Take(count)
            .ToListAsync(cancellationToken);
}
