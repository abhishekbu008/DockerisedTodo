using TodoService.Application.Abstractions;

namespace TodoService.Application.Features.Todos;

/// <summary>Use case: list todos with pagination.</summary>
public sealed class GetTodosHandler(ITodoRepository repository)
{
    public async Task<PagedResult<TodoItemDto>> HandleAsync(GetTodosQuery query, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await repository.GetPagedAsync(query.Page, query.PageSize, cancellationToken);

        var dtos = items.Select(TodoItemDto.FromEntity).ToList();
        return PagedResult<TodoItemDto>.Create(dtos, query.Page, query.PageSize, totalCount);
    }
}