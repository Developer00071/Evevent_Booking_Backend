using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface IReviewRepository
{
    Task<PagedResponse<ReviewDto>> GetByEventPagedAsync(int eventId, PageRequest pageRequest, CancellationToken cancellationToken);
    Task<bool> ExistsAsync(int eventId, int attendeeId, CancellationToken cancellationToken);
    void Add(Review review);
}
