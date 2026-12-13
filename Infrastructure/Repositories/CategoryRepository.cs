using Application.Abstractions.Persistence;
using Application.Common;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Data;
using Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class CategoryRepository(AppDbContext dbContext) : ICategoryRepository
{
    public Task<PagedResponse<CategoryDto>> GetPagedAsync(PageRequest pageRequest, CancellationToken cancellationToken) =>
        dbContext.Categories.AsNoTracking()
            .OrderBy(category => category.Name).ThenBy(category => category.Id)
            .Select(Projections.Category)
            .ToPagedResponseAsync(pageRequest, cancellationToken);

    public Task<List<Category>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken) =>
        dbContext.Categories.Where(category => ids.Contains(category.Id)).ToListAsync(cancellationToken);
}
