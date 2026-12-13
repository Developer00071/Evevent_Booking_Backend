using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Application.Common;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;

namespace Application.Services;

public class ReportService(
    IReportRepository reportRepository,
    IEventRepository eventRepository,
    ICurrentUser currentUser) : IReportService
{
    public async Task<List<TicketTypeSalesDto>> GetEventSalesAsync(int eventId, CancellationToken cancellationToken = default)
    {
        var eventEntity = await eventRepository.GetByIdAsync(eventId, cancellationToken)
            ?? throw NotFoundException.For("Event");
        currentUser.EnsureCanManageEvent(eventEntity.OrganizerId);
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
