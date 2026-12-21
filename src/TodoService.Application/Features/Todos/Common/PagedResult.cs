namespace TodoService.Application.Features.Todos;

/// <summary>Pagination envelope for list responses.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
    public static PagedResult<T> Create(IReadOnlyList<T> items, int page, int pageSize, int totalCount) =>
        new(items, page, pageSize, totalCount, pageSize <= 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize));
}