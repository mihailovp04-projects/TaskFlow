using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Abstractions;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Data;

namespace TaskFlow.Infrastructure.Dashboard;

public sealed class DashboardService(TaskFlowDbContext db) : IDashboardService
{
    public const int OverdueListSize = 10;

    public async Task<UserDashboard> GetAsync(string ownerId, DateTime now, CancellationToken ct = default)
    {
        var today = now.Date;

        var tasks = db.Tasks
            .AsNoTracking()
            .Where(t => t.OwnerId == ownerId);

        var byStatus = await tasks
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var byPriority = await tasks
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var overdue = tasks.Where(t => t.Status != TaskItemStatus.Done && t.DueDate < today);

        var overdueCount = await overdue.CountAsync(ct);

        var overdueTasks = await overdue
            .OrderBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .Take(OverdueListSize)
            .ToListAsync(ct);

        var stats = new TaskStats(
            byStatus.Sum(x => x.Count),
            byStatus.ToDictionary(x => x.Status, x => x.Count),
            byPriority.ToDictionary(x => x.Priority, x => x.Count),
            overdueCount);

        return new UserDashboard(stats, overdueTasks);
    }
}