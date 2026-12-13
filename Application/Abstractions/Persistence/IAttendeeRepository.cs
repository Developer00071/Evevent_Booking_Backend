using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IAttendeeRepository
{
    Task<PagedResponse<AttendeeDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken);
    Task<Attendee?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<Attendee?> GetWithProfileAsync(int id, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);
    void Add(Attendee attendee);
}
