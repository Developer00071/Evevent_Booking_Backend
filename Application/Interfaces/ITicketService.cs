using Application.DTOs;

namespace Application.Interfaces;

public interface ITicketService
{
    Task<TicketDto> GetAsync(Guid code, CancellationToken cancellationToken = default);
    /// <summary>PNG with the QR code of the ticket (same access rules as reading the ticket).</summary>
    Task<byte[]> GetQrCodeAsync(Guid code, CancellationToken cancellationToken = default);
    Task CheckInAsync(Guid code, CancellationToken cancellationToken = default);
}
