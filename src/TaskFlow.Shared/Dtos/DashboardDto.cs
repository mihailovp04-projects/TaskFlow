namespace TaskFlow.Shared.Dtos;

public sealed record DashboardDto
{
    public int Total { get; init; }
    public IReadOnlyDictionary<string, int> ByStatus { get; init; } = new Dictionary<string, int>();
    public IReadOnlyDictionary<string, int> ByPriority { get; init; } = new Dictionary<string, int>();
    public int Overdue { get; init; }
    public IReadOnlyList<TaskDto> OverdueTasks { get; init; } = [];
}