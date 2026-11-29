namespace TaskFlow.Shared.Dtos;

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }

    // Вычисляемые свойства попадают в JSON, при чтении на клиенте пересчитываются
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;

    // Та же страница с другим типом элементов: в контроллере TaskItem -> TaskDto
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) => new()
    {
        Items = Items.Select(map).ToList(),
        Page = Page,
        PageSize = PageSize,
        TotalCount = TotalCount
    };
}
