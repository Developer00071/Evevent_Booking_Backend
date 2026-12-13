namespace Application.Common;

/// <summary>Paging parameters taken from the query string: <c>?page=1&amp;pageSize=20</c>.</summary>
public class PageRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Page number, starting from 1.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Items per page, 1–100.</summary>
    public int PageSize { get; set; } = DefaultPageSize;

    public int Skip => (Page - 1) * PageSize;
}
