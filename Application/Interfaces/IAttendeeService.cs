using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IAttendeeService
{
    Task<AttendeeDto> CreateAsync(CreateAttendeeDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<AttendeeDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default);
    Task<AttendeeProfileDto> GetProfileAsync(int id, CancellationToken cancellationToken = default);
    Task UpdateProfileAsync(int id, UpdateAttendeeProfileDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<OrderDto>> GetOrdersAsync(int id, PageRequest pageRequest, CancellationToken cancellationToken = default);
    Task<PagedResponse<TicketDto>> GetTicketsAsync(int id, PageRequest pageRequest, CancellationToken cancellationToken = default);
}
