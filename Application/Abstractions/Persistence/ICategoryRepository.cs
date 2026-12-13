using Application.Common;
using Application.DTOs;
using Domain.Entities;

namespace Application.Abstractions.Persistence;

public interface ICategoryRepository
{
    Task<PagedResponse<CategoryDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken);

    /// <summary>Tracked categories with the given ids (for linking to an event).</summary>
    Task<List<Category>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);
}
