using System.ComponentModel.DataAnnotations;

namespace Application.Common;

/// <summary>Paging parameters taken from the query string: <c>?page=1&amp;pageSize=20</c>.</summary>
public class PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; set; } = DefaultPageSize;

    public int Skip => (Page - 1) * PageSize;
}
