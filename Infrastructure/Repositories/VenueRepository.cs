using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class VenueRepository(AppDbContext dbContext) : IVenueRepository
{
    public Task<PagedResponse<VenueDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Venues.AsNoTracking()
            .OrderBy(venue => venue.Name).ThenBy(venue => venue.Id)
            .Select(Projections.Venue)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<Venue?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Venues.FirstOrDefaultAsync(venue => venue.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Venues.AnyAsync(venue => venue.Id == id, cancellationToken);

    public Task<bool> HasEventsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Events.IgnoreQueryFilters().AnyAsync(eventEntity => eventEntity.VenueId == id, cancellationToken);

    public void Add(Venue venue) => dbContext.Venues.Add(venue);

    public void Remove(Venue venue) => dbContext.Venues.Remove(venue);
}
