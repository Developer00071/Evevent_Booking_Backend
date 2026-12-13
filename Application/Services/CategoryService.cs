using Application.Abstractions.Caching;
using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Application.Interfaces;

namespace Application.Services;

public class CategoryService(ICategoryRepository categoryRepository, ICacheService cache) : ICategoryService
{
    public Task<PagedResponse<CategoryDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken = default) =>
        cache.GetOrCreateAsync(
            CacheKeys.Categories(pageRequest.Page, pageRequest.PageSize),
            ct => categoryRepository.GetPagedAsync(pageRequest, ct),
            CacheKeys.CategoriesExpiration,
            [CacheKeys.CategoriesTag],
            cancellationToken);
}
