using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReviewRepository(AppDbContext dbContext) : IReviewRepository
{
    public Task<PagedResponse<ReviewDto>> GetByEventPagedAsync(int eventId, PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Reviews.AsNoTracking()
            .Where(review => review.EventId == eventId)
            .OrderByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id)
            .Select(Projections.Review)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<bool> ExistsAsync(int eventId, int attendeeId, CancellationToken cancellationToken) =>
        dbContext.Reviews.AnyAsync(review => review.EventId == eventId && review.AttendeeId == attendeeId, cancellationToken);

    public void Add(Review review) => dbContext.Reviews.Add(review);
}
