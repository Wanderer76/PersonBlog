using System.ComponentModel.DataAnnotations;

namespace Shared.Models;

public class PagedListViewModel<T>(int totalPageCount, int pageSize, int totalPostsCount, IReadOnlyList<T> items)
{
    [Required]
    public int TotalPageCount { get; init; } = totalPageCount;
    [Required]
    public int PageSize { get; init; } = pageSize;
    [Required]
    public int TotalPostsCount { get; init; } = totalPostsCount;
    [Required]
    public IReadOnlyList<T> Items { get; init; } = items;
}

public sealed class PageRequest
{
    [Range(1, int.MaxValue)]
    public int Page { get; init; }

    [Range(0, int.MaxValue)]
    public int PageSize { get; init; }

    public Direction Direction { get; init; }

    public PageRequest(int page, int pageSize, Direction direction)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(pageSize);

        Page = page;
        PageSize = pageSize;
        Direction = direction;
    }
}

public enum Direction { Asc, Desc }

public static class PagedListViewModel
{
    public static PagedListViewModel<T> Create<T>(IEnumerable<T> items, int pageSize, int totalCount) => new((int)Math.Ceiling((double)totalCount / pageSize), pageSize, totalCount, [.. items]);

    public static PagedListViewModel<T> ToPagedList<T>(this IEnumerable<T> items, int pageSize, int totalCount) => Create(items, pageSize, totalCount);
}
