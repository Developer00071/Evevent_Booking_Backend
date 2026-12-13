using Application.Abstractions.Persistence;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;

namespace Application.Services;

public class ReportService(IReportRepository reportRepository, IEventRepository eventRepository) : IReportService
{
    public async Task<List<TicketTypeSalesDto>> GetEventSalesAsync(int eventId, CancellationToken cancellationToken = default)
    {
        if (!await eventRepository.ExistsAsync(eventId, cancellationToken))
        {
            throw NotFoundException.For("Event");
        }

        return await reportRepository.GetEventSalesAsync(eventId, cancellationToken);
    }

    public Task<List<TopEventDto>> GetTopEventsAsync(int count, CancellationToken cancellationToken = default)
    {
        if (count is < 1 or > 100)
        {
            throw new BadRequestException("count must be between 1 and 100.");
        }

        return reportRepository.GetTopEventsAsync(count, cancellationToken);
    }
}
