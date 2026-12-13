using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public Task<OrderDto?> GetDtoAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .Where(order => order.Id == id)
            .Select(Projections.Order)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<PagedResponse<OrderDto>> GetByAttendeePagedAsync(int attendeeId, PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Orders.AsNoTracking()
            .Where(order => order.AttendeeId == attendeeId)
            .OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
            .Select(Projections.Order)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<Order?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Orders.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<Order?> GetWithTicketsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Include(order => order.Tickets).ThenInclude(ticket => ticket.TicketType)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    public Task<List<Order>> GetPendingCreatedBeforeAsync(DateTime createdBefore, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Where(order => order.Status == OrderStatus.Pending && order.CreatedAt <= createdBefore)
            .Include(order => order.Tickets).ThenInclude(ticket => ticket.TicketType)
            .ToListAsync(cancellationToken);

    public Task<List<Order>> GetActiveForEventAsync(int eventId, CancellationToken cancellationToken) =>
        dbContext.Orders
            .Where(order => (order.Status == OrderStatus.Pending || order.Status == OrderStatus.Paid) &&
                order.Tickets.Any(ticket => ticket.TicketType.EventId == eventId))
            .Include(order => order.Attendee)
            .Include(order => order.Tickets).ThenInclude(ticket => ticket.TicketType)
            .ToListAsync(cancellationToken);

    public void Add(Order order) => dbContext.Orders.Add(order);
}
