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
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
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
        db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == ownerId, ct);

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

        // Правила переходов живут в домене (неделя 2); недопустимый переход -> InvalidOperationException
        switch (newStatus)
        {
            case TaskItemStatus.InProgress:
                task.Start();
                break;
            case TaskItemStatus.Done:
                task.Complete(timeProvider.GetUtcNow().UtcDateTime);
                break;
            case TaskItemStatus.Todo:
                task.Reopen();
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(newStatus), newStatus, "Unknown task status.");
        }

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

    public Task<bool> ProjectExistsAsync(int projectId, CancellationToken ct = default) =>
        db.Projects.AnyAsync(p => p.Id == projectId, ct);
}
