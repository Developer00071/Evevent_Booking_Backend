using Application.Common;
using Application.DTOs;

namespace Application.Interfaces;

public interface IEventService
{
    Task<PagedResponse<EventDto>> GetCatalogAsync(EventQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<EventDetailsDto> GetDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<EventDto> CreateAsync(CreateEventDto dto, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, UpdateEventDto dto, CancellationToken cancellationToken = default);
    Task PublishAsync(int id, CancellationToken cancellationToken = default);
    Task CancelAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<TicketTypeDto> AddTicketTypeAsync(int eventId, CreateTicketTypeDto dto, CancellationToken cancellationToken = default);
    Task<PagedResponse<ReviewDto>> GetReviewsAsync(int eventId, PageRequest pageRequest, CancellationToken cancellationToken = default);
    Task<ReviewDto> AddReviewAsync(int eventId, CreateReviewDto dto, CancellationToken cancellationToken = default);
}
