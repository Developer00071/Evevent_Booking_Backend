using Application.DTOs;

namespace Application.Interfaces;

public interface ITicketService
{
    Task<TicketDto> GetTicket(Guid code);
    Task CheckIn(Guid code);
}
