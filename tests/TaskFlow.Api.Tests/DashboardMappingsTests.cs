using TaskFlow.Api.Mappings;
using TaskFlow.Domain.Abstractions;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Dashboard;

namespace TaskFlow.Api.Tests;

public class DashboardMappingsTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(TaskItemStatus.Todo)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done)]
    public void ToDto_StatusWithoutTasks_ReturnsZero(TaskItemStatus status)
    {
        var dashboard = EmptyDashboard();

        var dto = dashboard.ToDto(Now);

        Assert.Equal(0, dto.ByStatus[status.ToString()]);
    }

    [Theory]
    [InlineData(TaskPriority.Low)]
    [InlineData(TaskPriority.Medium)]
    [InlineData(TaskPriority.High)]
    [InlineData(TaskPriority.Critical)]
    public void ToDto_PriorityWithoutTasks_ReturnsZero(TaskPriority priority)
    {
        var dashboard = EmptyDashboard();

        var dto = dashboard.ToDto(Now);

        Assert.Equal(0, dto.ByPriority[priority.ToString()]);
    }

    [Fact]
    public void ToDto_StatsWithCounts_CopiesTotalsAndOverdueTasks()
    {
        var overdue = new TaskItem("Late", TaskPriority.High, Now.AddDays(-2));
        var stats = new TaskStats(
            5,
            new Dictionary<TaskItemStatus, int> { [TaskItemStatus.Todo] = 5 },
            new Dictionary<TaskPriority, int> { [TaskPriority.High] = 5 },
            1);
        var dashboard = new UserDashboard(stats, [overdue]);

        var dto = dashboard.ToDto(Now);

        Assert.Equal(5, dto.Total);
        Assert.Equal(5, dto.ByStatus["Todo"]);
        Assert.Equal(1, dto.Overdue);
        Assert.True(Assert.Single(dto.OverdueTasks).IsOverdue);
    }

    private static UserDashboard EmptyDashboard() =>
        new(new TaskStats(0, new Dictionary<TaskItemStatus, int>(), new Dictionary<TaskPriority, int>(), 0), []);
}