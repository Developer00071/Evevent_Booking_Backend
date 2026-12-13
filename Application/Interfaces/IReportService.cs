using Application.DTOs;

namespace Application.Interfaces;

public interface IReportService
{
    Task<List<TicketTypeSalesDto>> GetEventSalesAsync(int eventId, CancellationToken cancellationToken = default);
    Task<List<TopEventDto>> GetTopEventsAsync(int count, CancellationToken cancellationToken = default);
}
