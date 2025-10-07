using Microsoft.EntityFrameworkCore;

namespace Application.Common;

/// <summary>
/// Helper class for efficient pagination operations
/// </summary>
public static class PaginationHelper
{
    /// <summary>
    /// Default page size
    /// </summary>
    public const int DefaultPageSize = 20;

    /// <summary>
    /// Maximum allowed page size
    /// </summary>
    public const int MaxPageSize = 100;

    /// <summary>
    /// Validates and normalizes pagination parameters
    /// </summary>
    public static (int page, int pageSize, int skip) ValidateAndNormalize(int page, int pageSize)
    {
        // Ensure page is at least 1
        page = Math.Max(1, page);

        // Ensure page size is within bounds
        pageSize = Math.Max(1, Math.Min(MaxPageSize, pageSize));

        // Calculate skip amount
        var skip = (page - 1) * pageSize;

        return (page, pageSize, skip);
    }

    /// <summary>
    /// Creates a paginated response with efficient counting
    /// </summary>
    public static async Task<PaginatedResponse<T>> CreatePaginatedResponseAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize, skip) = ValidateAndNormalize(page, pageSize);

        // Execute count and data queries in parallel for better performance
        var countTask = query.CountAsync(cancellationToken);
        var dataTask = query.Skip(skip).Take(normalizedPageSize).ToListAsync(cancellationToken);

        await Task.WhenAll(countTask, dataTask);

        var totalCount = await countTask;
        var items = await dataTask;

        return new PaginatedResponse<T>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    /// <summary>
    /// Creates a paginated response with pre-calculated total count (for performance optimization)
    /// </summary>
    public static async Task<PaginatedResponse<T>> CreatePaginatedResponseAsync<T>(
        IQueryable<T> query,
        int page,
        int pageSize,
        int totalCount,
        CancellationToken cancellationToken = default)
    {
        var (normalizedPage, normalizedPageSize, skip) = ValidateAndNormalize(page, pageSize);

        var items = await query.Skip(skip).Take(normalizedPageSize).ToListAsync(cancellationToken);

        return new PaginatedResponse<T>(items, totalCount, normalizedPage, normalizedPageSize);
    }

    /// <summary>
    /// Creates a cursor-based pagination response for better performance on large datasets
    /// </summary>
    public static async Task<CursorPaginatedResponse<T>> CreateCursorPaginatedResponseAsync<T, TKey>(
        IQueryable<T> query,
        Func<T, TKey> keySelector,
        TKey? cursor,
        int pageSize,
        bool ascending = true,
        CancellationToken cancellationToken = default) where TKey : IComparable<TKey>
    {
        var normalizedPageSize = Math.Max(1, Math.Min(MaxPageSize, pageSize));

        // Apply cursor filtering if provided
        if (cursor != null)
        {
            if (ascending)
            {
                query = query.Where(x => keySelector(x).CompareTo(cursor) > 0);
            }
            else
            {
                query = query.Where(x => keySelector(x).CompareTo(cursor) < 0);
            }
        }

        // Take one extra item to determine if there are more pages
        var items = await query.Take(normalizedPageSize + 1).ToListAsync(cancellationToken);

        var hasNextPage = items.Count > normalizedPageSize;
        if (hasNextPage)
        {
            items = items.Take(normalizedPageSize).ToList();
        }

        var nextCursor = items.Any() ? keySelector(items.Last()) : default;

        return new CursorPaginatedResponse<T>
        {
            Items = items,
            HasNextPage = hasNextPage,
            NextCursor = nextCursor?.ToString(),
            PageSize = normalizedPageSize
        };
    }

    /// <summary>
    /// Calculates total pages from total count and page size
    /// </summary>
    public static int CalculateTotalPages(int totalCount, int pageSize)
    {
        return (int)Math.Ceiling((double)totalCount / pageSize);
    }

    /// <summary>
    /// Checks if a page number is valid for the given total count and page size
    /// </summary>
    public static bool IsValidPage(int page, int totalCount, int pageSize)
    {
        if (page < 1)
            return false;
        if (totalCount == 0)
            return page == 1;

        var totalPages = CalculateTotalPages(totalCount, pageSize);
        return page <= totalPages;
    }
}

/// <summary>
/// Response model for cursor-based pagination
/// </summary>
public class CursorPaginatedResponse<T>
{
    public List<T> Items { get; set; } = new();
    public bool HasNextPage { get; set; }
    public string? NextCursor { get; set; }
    public int PageSize { get; set; }
}