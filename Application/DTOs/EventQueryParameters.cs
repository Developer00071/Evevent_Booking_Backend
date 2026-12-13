using Application.Common;

namespace Application.DTOs;

/// <summary>Filters, sorting and paging for the public event catalog.</summary>
public class EventQueryParameters : PageRequest
{
    public string? City { get; set; }

    public int? CategoryId { get; set; }

    public DateTime? DateFrom { get; set; }

    public DateTime? DateTo { get; set; }

    public decimal? MaxPrice { get; set; }

    /// <summary>Case-insensitive search in the event title.</summary>
    public string? Search { get; set; }

    /// <summary>date, price or title.</summary>
    public string SortBy { get; set; } = "date";

    /// <summary>asc or desc.</summary>
    public string SortDir { get; set; } = "asc";

    /// <summary>Stable key for caching: the same filters always produce the same key.</summary>
    public string ToCacheKey() =>
        $"city={City?.Trim().ToLowerInvariant()}|cat={CategoryId}|from={DateFrom:O}|to={DateTo:O}|max={MaxPrice}|q={Search?.Trim().ToLowerInvariant()}" +
        $"|sort={SortBy.ToLowerInvariant()}:{SortDir.ToLowerInvariant()}|p={Page}|s={PageSize}";
}
