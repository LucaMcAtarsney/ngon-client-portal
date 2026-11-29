namespace ClientPortal.Application.Common;

/// <summary>A page of results plus the totals a client needs to render paging.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;
}

/// <summary>Common list parameters: paging, a free-text search and an optional status filter.</summary>
public record ListQuery
{
    private const int MaxPageSize = 200;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? Search { get; init; }
    public string? Status { get; init; }

    public int NormalizedPage => Page < 1 ? 1 : Page;
    public int NormalizedPageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    public string? Trimmed => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();
}

public static class PagedResultExtensions
{
    /// <summary>Orders (newest first), pages in memory and projects each item.</summary>
    public static PagedResult<TOut> ToPagedResult<TIn, TOut>(
        this IReadOnlyList<TIn> ordered, ListQuery query, Func<TIn, TOut> map)
    {
        var page = query.NormalizedPage;
        var size = query.NormalizedPageSize;
        var items = ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(map)
            .ToList();

        return new PagedResult<TOut>(items, page, size, ordered.Count);
    }
}
