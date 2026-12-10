using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Web.Services;

// Реализация в памяти: имитирует API с задержкой сети, чтобы были видны состояния загрузки
public sealed class FakeTaskApiClient : ITaskApiClient
{
    private static readonly TimeSpan Latency = TimeSpan.FromMilliseconds(400);

    private readonly List<TaskDto> _tasks = [];
    private readonly List<ProjectDto> _projects = [];
    private int _nextTaskId = 1;
    private int _nextProjectId = 1;

    public FakeTaskApiClient()
    {
        Seed();
    }

    public async Task<PagedResult<TaskDto>> GetTasksAsync(TaskQuery query, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        // Та же логика, что в UserTaskService на сервере, только в памяти
        IEnumerable<TaskDto> filtered = _tasks;

        if (query.Status is { } status)
            filtered = filtered.Where(t => t.Status == status);
        if (query.Priority is { } priority)
            filtered = filtered.Where(t => t.Priority == priority);
        if (query.ProjectId is { } projectId)
            filtered = filtered.Where(t => t.ProjectId == projectId);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            filtered = filtered.Where(t => t.Title.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (t.Description?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        var ordered = filtered
            .OrderBy(t => t.Status)
            .ThenByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .ToList();

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, TaskQuery.MaxPageSize);

        return new PagedResult<TaskDto>
        {
            Items = ordered.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = ordered.Count
        };
    }


    public async Task<TaskDto?> GetTaskAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return _tasks.FirstOrDefault(t => t.Id == id);
    }
    public async Task<ProjectDto?> GetProjectAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return _projects.FirstOrDefault(p => p.Id == id);
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var task = new TaskDto
        {
            Id = _nextTaskId++,
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            Status = TaskItemStatus.Todo,
            DueDate = request.DueDate,
            ProjectId = request.ProjectId,
            CreatedAt = DateTime.UtcNow,
            Tags = request.Tags ?? []
        };

        _tasks.Add(task);
        return task;
    }

    public async Task<bool> UpdateTaskAsync(int id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var index = _tasks.FindIndex(t => t.Id == id);
        if (index < 0)
        {
            return false;
        }

        // record неизменяем: создаём копию с новыми значениями
        _tasks[index] = _tasks[index] with
        {
            Title = request.Title.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            DueDate = request.DueDate,
            ProjectId = request.ProjectId,
            Tags = request.Tags ?? _tasks[index].Tags
        };
        return true;
    }

    public async Task<bool> ChangeStatusAsync(int id, TaskItemStatus status, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var index = _tasks.FindIndex(t => t.Id == id);
        if (index < 0)
        {
            return false;
        }

        _tasks[index] = _tasks[index] with
        {
            Status = status,
            CompletedAt = status == TaskItemStatus.Done ? DateTime.UtcNow : null
        };
        return true;
    }

    public async Task<bool> DeleteTaskAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return _tasks.RemoveAll(t => t.Id == id) > 0;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);
        return _projects
            .OrderBy(p => p.Name)
            .Select(p => p with { TaskCount = _tasks.Count(t => t.ProjectId == p.Id) })
            .ToList();
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var name = request.Name.Trim();
        if (_projects.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Project '{name}' already exists.");
        }

        return AddProject(name, request.Description);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var today = DateTime.Today;
        var overdue = _tasks
            .Where(t => t.Status != TaskItemStatus.Done && t.DueDate?.Date < today)
            .OrderBy(t => t.DueDate)
            .ToList();

        return new DashboardDto
        {
            Total = _tasks.Count,
            ByStatus = Enum.GetValues<TaskItemStatus>().ToDictionary(s => s.ToString(), s => _tasks.Count(t => t.Status == s)),
            ByPriority = Enum.GetValues<TaskPriority>().ToDictionary(p => p.ToString(), p => _tasks.Count(t => t.Priority == p)),
            Overdue = overdue.Count,
            OverdueTasks = overdue.Take(10).ToList()
        };
    }

    public async Task<bool> UpdateProjectAsync(int id, UpdateProjectRequest request, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        var index = _projects.FindIndex(p => p.Id == id);
        if (index < 0)
            return false;

        var name = request.Name.Trim();
        if (_projects.Any(p => p.Id != id && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException($"Project '{name}' already exists.");

        _projects[index] = _projects[index] with { Name = name, Description = request.Description, Color = request.Color };
        return true;
    }

    public async Task<bool> DeleteProjectAsync(int id, CancellationToken ct = default)
    {
        await Task.Delay(Latency, ct);

        if (_tasks.Any(t => t.ProjectId == id))
            throw new InvalidOperationException($"Project {id} contains tasks and cannot be deleted.");

        return _projects.RemoveAll(p => p.Id == id) > 0;
    }

    private void Seed()
    {
        var website = AddProject("Website redesign", "New landing page and blog");
        var mobile = AddProject("Mobile app", "MVP for Android and iOS");
        AddProject("Internal tools", null);

        var today = DateTime.Today;
        AddTask("Prepare wireframes", "Home, pricing and contact pages", TaskPriority.High, TaskItemStatus.Done, today.AddDays(-5), website.Id);
        AddTask("Choose color palette", null, TaskPriority.Low, TaskItemStatus.Done, today.AddDays(-3), website.Id);
        AddTask("Implement landing page", "Responsive layout with Bootstrap 5", TaskPriority.Critical, TaskItemStatus.InProgress, today.AddDays(2), website.Id);
        AddTask("Write blog post about launch", null, TaskPriority.Medium, TaskItemStatus.Todo, today.AddDays(10), website.Id);
        AddTask("Set up push notifications", "Firebase for Android, APNs for iOS", TaskPriority.High, TaskItemStatus.Todo, today.AddDays(-1), mobile.Id);
        AddTask("Login screen", null, TaskPriority.Critical, TaskItemStatus.InProgress, today.AddDays(1), mobile.Id);
        AddTask("Renew domain", "Expires at the end of the month", TaskPriority.Medium, TaskItemStatus.Todo, today.AddDays(-2), null);
        AddTask("Read about Blazor lifecycle", null, TaskPriority.Low, TaskItemStatus.Todo, null, null);
    }

    private ProjectDto AddProject(string name, string? description)
    {
        var project = new ProjectDto { Id = _nextProjectId++, Name = name, Description = description };
        _projects.Add(project);
        return project;
    }

    private void AddTask(string title, string? description, TaskPriority priority, TaskItemStatus status, DateTime? dueDate, int? projectId)
    {
        _tasks.Add(new TaskDto
        {
            Id = _nextTaskId++,
            Title = title,
            Description = description,
            Priority = priority,
            Status = status,
            DueDate = dueDate,
            CompletedAt = status == TaskItemStatus.Done ? DateTime.UtcNow.AddDays(-1) : null,
            ProjectId = projectId,
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        });
    }
}
