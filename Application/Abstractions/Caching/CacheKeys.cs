namespace Application.Abstractions.Caching;

/// <summary>Cache keys, tags and lifetimes used by the services.</summary>
public static class CacheKeys
{
    public const string EventCatalogTag = "events:catalog";
    public const string CategoriesTag = "categories";

    public static readonly TimeSpan EventCatalogExpiration = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan EventDetailsExpiration = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan CategoriesExpiration = TimeSpan.FromHours(1);

    public static string EventCatalog(string filterKey) => $"events:catalog:{filterKey}";
    public static string EventDetails(int eventId) => $"events:details:{eventId}";
    public static string EventTag(int eventId) => $"event:{eventId}";
    public static string Categories(int page, int pageSize) => $"categories:{page}:{pageSize}";
}
