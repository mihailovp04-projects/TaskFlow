using Microsoft.EntityFrameworkCore;
using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Infrastructure.Data;
using TaskFlow.Shared.Dtos;


namespace TaskFlow.Infrastructure.Tasks;

public sealed class UserTaskService(TaskFlowDbContext db, TimeProvider timeProvider) : IUserTaskService
{
    public async Task<PagedResult<TaskItem>> GetPageAsync(string ownerId, TaskQuery query, CancellationToken ct = default)
    {
        // Защита на случай вызова сервиса не из контроллера (там уже работает [Range])
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, TaskQuery.MaxPageSize);

        // IQueryable - описание запроса; SQL ещё не выполнен. Только чтение: без отслеживания
        IQueryable<TaskItem> tasks = db.Tasks
    .AsNoTracking()
    .Include(t => t.Tags)
    .Where(t => t.OwnerId == ownerId);

        if (query.Status is { } status)
            tasks = tasks.Where(t => t.Status == status);

        if (query.Priority is { } priority)
            tasks = tasks.Where(t => t.Priority == priority);

        if (query.ProjectId is { } projectId)
            tasks = tasks.Where(t => t.ProjectId == projectId);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            tasks = tasks.Where(t => t.Title.Contains(term)
                || (t.Description != null && t.Description.Contains(term)));
        }

        // Первый SQL: общее количество с учётом фильтров (до Skip/Take)
        var totalCount = await tasks.CountAsync(ct);

        // Второй SQL: одна страница; последний ключ сортировки уникальный
        var items = await tasks
    .OrderBy(t => t.DueDate == null)
    .ThenBy(t => t.DueDate)
    .ThenByDescending(t => t.Priority == TaskPriority.Critical ? 3
        : t.Priority == TaskPriority.High ? 2
        : t.Priority == TaskPriority.Medium ? 1
        : 0)
    .ThenBy(t => t.Id)
    .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<TaskItem>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // С отслеживанием: контроллер может изменить задачу и вызвать UpdateAsync
    public Task<TaskItem?> GetByIdAsync(string ownerId, int id, CancellationToken ct = default) =>
        db.Tasks
            .Include(t => t.Tags)
            .FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == ownerId, ct);

    public async Task<TaskItem> CreateAsync(string ownerId, TaskItem task, CancellationToken ct = default)
    {
        task.CreatedAt = timeProvider.GetUtcNow().UtcDateTime;
        task.AssignOwner(ownerId);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);
        return task;
    }

    public Task UpdateAsync(TaskItem task, CancellationToken ct = default) =>
        db.SaveChangesAsync(ct);

    public async Task<TaskItem?> ChangeStatusAsync(string ownerId, int id, TaskItemStatus newStatus, CancellationToken ct = default)
    {
        var task = await GetByIdAsync(ownerId, id, ct);
        if (task is null)
            return null;

        task.ChangeStatus(newStatus, timeProvider.GetUtcNow().UtcDateTime);

        await db.SaveChangesAsync(ct);
        return task;
    }

    public async Task<bool> DeleteAsync(string ownerId, int id, CancellationToken ct = default)
    {
        var task = await GetByIdAsync(ownerId, id, ct);
        if (task is null)
            return false;

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<bool> ProjectExistsAsync(string ownerId, int projectId, CancellationToken ct = default) =>
    db.Projects.AnyAsync(p => p.Id == projectId && p.OwnerId == ownerId, ct);

    public async Task AssignTagsAsync(TaskItem task, IReadOnlyCollection<string> names, CancellationToken ct = default)
    {
        var cleaned = names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var lowered = cleaned.Select(n => n.ToLowerInvariant()).ToList();
        var existing = await db.Tags
            .Where(t => lowered.Contains(t.Name.ToLower()))
            .ToListAsync(ct);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var tags = cleaned
            .Select(name => existing.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? new Tag(name) { CreatedAt = now })
            .ToList();

        task.ReplaceTags(tags);
    }
}
