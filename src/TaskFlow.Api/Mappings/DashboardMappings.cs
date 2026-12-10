using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Dashboard;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Mappings;

public static class DashboardMappings
{
    public static DashboardDto ToDto(this UserDashboard dashboard, DateTime now) => new()
    {
        Total = dashboard.Stats.Total,
        ByStatus = Enum.GetValues<TaskItemStatus>()
            .ToDictionary(s => s.ToString(), s => dashboard.Stats.ByStatus.GetValueOrDefault(s)),
        ByPriority = Enum.GetValues<TaskPriority>()
            .ToDictionary(p => p.ToString(), p => dashboard.Stats.ByPriority.GetValueOrDefault(p)),
        Overdue = dashboard.Stats.Overdue,
        OverdueTasks = dashboard.OverdueTasks.Select(t => t.ToDto(now)).ToList()
    };
}