using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IAttendeeService
{
    Task<AttendeeDto> AddAttendee(AttendeeCreateDto dto);
    Task<PagedResponse<AttendeeDto>> GetAttendees(PageRequest pageRequest);
    Task UpdateAttendeeProfile(int id, AttendeeProfileDto dto);
    Task<PagedResponse<OrderDto>> GetAttendeeOrders(int id, PageRequest pageRequest);
    Task<PagedResponse<TicketDto>> GetAttendeeTickets(int id, PageRequest pageRequest);
}
