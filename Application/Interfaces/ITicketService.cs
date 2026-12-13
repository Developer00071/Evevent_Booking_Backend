using Application.DTOs;

namespace Application.Interfaces;

public interface ITicketService
{
    Task<TicketDto> GetAsync(Guid code, CancellationToken cancellationToken = default);
    Task CheckInAsync(Guid code, CancellationToken cancellationToken = default);
}
