using TaskFlow.Domain.Abstractions;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Dashboard;

public sealed record UserDashboard(TaskStats Stats, IReadOnlyList<TaskItem> OverdueTasks);

public interface IDashboardService
{
    Task<UserDashboard> GetAsync(string ownerId, DateTime now, CancellationToken ct = default);
}