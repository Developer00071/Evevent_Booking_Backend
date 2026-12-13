using Microsoft.EntityFrameworkCore;

namespace Application.Common;

public static class QueryableExtensions
{
    /// <summary>
    /// Executes COUNT and the page query. The source must already be ordered deterministically
    /// (end the ordering with a unique key such as Id), otherwise rows can repeat between pages.
    /// </summary>
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = totalCount == 0
            ? []
            : await query.Skip(pageRequest.Skip).Take(pageRequest.PageSize).ToListAsync(cancellationToken);
        return new PagedResponse<T>
        {
            Items = items,
            Page = pageRequest.Page,
            PageSize = pageRequest.PageSize,
            TotalCount = totalCount
        };
    }
}
