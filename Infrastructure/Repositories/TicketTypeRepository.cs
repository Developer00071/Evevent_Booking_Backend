using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class TicketTypeRepository(AppDbContext dbContext) : ITicketTypeRepository
{
    public Task<List<TicketType>> GetByIdsWithEventAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        dbContext.TicketTypes.Include(ticketType => ticketType.Event)
            .Where(ticketType => ids.Contains(ticketType.Id))
            .ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(int eventId, string name, CancellationToken cancellationToken) =>
        dbContext.TicketTypes.AnyAsync(ticketType =>
            ticketType.EventId == eventId && ticketType.Name.ToLower() == name.ToLower(), cancellationToken);

    public void Add(TicketType ticketType) => dbContext.TicketTypes.Add(ticketType);
}
