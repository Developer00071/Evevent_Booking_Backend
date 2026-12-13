using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IOrganizerRepository
{
    Task<PagedResponse<OrganizerDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);
    void Add(Organizer organizer);
}
