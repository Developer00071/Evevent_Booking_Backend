using Application.DTOs;

namespace Application.Abstractions.Persistence;

/// <summary>Read-only sales analytics.</summary>
public interface IReportRepository
{
    Task<List<TicketTypeSalesDto>> GetEventSalesAsync(int eventId, CancellationToken cancellationToken);
    Task<List<TopEventDto>> GetTopEventsAsync(int count, CancellationToken cancellationToken);
}
