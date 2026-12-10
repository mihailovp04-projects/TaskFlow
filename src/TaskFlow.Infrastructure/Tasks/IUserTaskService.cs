using TaskFlow.Domain.Entities;
using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Infrastructure.Tasks;

// Задачи одного пользователя: каждый метод получает ownerId из токена
public interface IUserTaskService
{
    Task<PagedResult<TaskItem>> GetPageAsync(string ownerId, TaskQuery query, CancellationToken ct = default);

    // null = задачи нет или она принадлежит другому пользователю
    Task<TaskItem?> GetByIdAsync(string ownerId, int id, CancellationToken ct = default);

    Task<TaskItem> CreateAsync(string ownerId, TaskItem task, CancellationToken ct = default);

    // Сохраняет изменения задачи, полученной из GetByIdAsync этого же сервиса
    Task UpdateAsync(TaskItem task, CancellationToken ct = default);

    // null = не найдена; InvalidOperationException = недопустимый переход статуса
    Task<TaskItem?> ChangeStatusAsync(string ownerId, int id, TaskItemStatus newStatus, CancellationToken ct = default);

    Task<bool> DeleteAsync(string ownerId, int id, CancellationToken ct = default);

    Task<bool> ProjectExistsAsync(string ownerId, int projectId, CancellationToken ct = default);

    Task AssignTagsAsync(TaskItem task, IReadOnlyCollection<string> names, CancellationToken ct = default);
}
