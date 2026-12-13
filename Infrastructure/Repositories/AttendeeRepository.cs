using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class AttendeeRepository(AppDbContext dbContext) : IAttendeeRepository
{
    public Task<PagedResponse<AttendeeDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Attendees.AsNoTracking()
            .OrderBy(attendee => attendee.Id)
            .Select(Projections.Attendee)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<Attendee?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Attendees.FirstOrDefaultAsync(attendee => attendee.Id == id, cancellationToken);

    public Task<Attendee?> GetWithProfileAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Attendees.Include(attendee => attendee.Profile)
            .FirstOrDefaultAsync(attendee => attendee.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken) =>
        dbContext.Attendees.AnyAsync(attendee => attendee.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        dbContext.Attendees.AnyAsync(attendee => attendee.Email == email, cancellationToken);

    public void Add(Attendee attendee) => dbContext.Attendees.Add(attendee);
}
