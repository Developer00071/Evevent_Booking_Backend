using Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Queries;

public static class QueryableExtensions
{
    /// <summary>
    /// Executes COUNT and the page query. The source must be ordered deterministically
    /// (end the ordering with a unique key such as Id), otherwise rows can repeat between pages.
    /// </summary>
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query, PageRequest pageRequest, CancellationToken cancellationToken)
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

    /// <summary>Escapes LIKE wildcards so user input is matched literally.</summary>
    public static string EscapeLike(this string value) =>
        value.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_");
}
