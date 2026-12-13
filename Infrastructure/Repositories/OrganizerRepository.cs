using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class OrganizerRepository(AppDbContext dbContext) : IOrganizerRepository
{
    public Task<PagedResponse<OrganizerDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Organizers.AsNoTracking()
            .OrderBy(organizer => organizer.CompanyName).ThenBy(organizer => organizer.Id)
            .Select(Projections.Organizer)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Organizers.AnyAsync(organizer => organizer.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Organizers.AnyAsync(organizer => organizer.ContactEmail == email, cancellationToken);

    public void Add(Organizer organizer) => dbContext.Organizers.Add(organizer);
}
