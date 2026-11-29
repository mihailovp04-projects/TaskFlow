using System.ComponentModel.DataAnnotations;
using System.Globalization;
using TaskFlow.Domain.Enums;

namespace TaskFlow.Shared.Dtos;

public class TaskQuery
{
    public const int MaxPageSize = 100;

    public TaskItemStatus? Status { get; set; }

    public TaskPriority? Priority { get; set; }

    public int? ProjectId { get; set; }

    [StringLength(100, ErrorMessage = "Search must be at most 100 characters.")]
    public string? Search { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Page must be 1 or greater.")]
    public int Page { get; set; } = 1;

    [Range(1, MaxPageSize, ErrorMessage = "PageSize must be between 1 and 100.")]
    public int PageSize { get; set; } = 20;

    // Клиент превращает объект в строку запроса; сервер привязывает её обратно к TaskQuery
    public string ToQueryString()
    {
        var parts = new List<string>
        {
            "page=" + Page.ToString(CultureInfo.InvariantCulture),
            "pageSize=" + PageSize.ToString(CultureInfo.InvariantCulture)
        };

        if (Status is not null)
            parts.Add("status=" + Status);
        if (Priority is not null)
            parts.Add("priority=" + Priority);
        if (ProjectId is not null)
            parts.Add("projectId=" + ProjectId.Value.ToString(CultureInfo.InvariantCulture));
        if (!string.IsNullOrWhiteSpace(Search))
            parts.Add("search=" + Uri.EscapeDataString(Search.Trim()));

        return "?" + string.Join("&", parts);
    }
}
