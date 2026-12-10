using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Web.Services;

public sealed class HttpTaskApiClient(HttpClient http) : ITaskApiClient
{
    // camelCase + enum строками: так же, как настроено в API
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<PagedResult<TaskDto>> GetTasksAsync(TaskQuery query, CancellationToken ct = default)
    {
        // Относительный путь без ведущего "/": складывается с BaseAddress
        using var response = await http.GetAsync("api/tasks" + query.ToQueryString(), ct);
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<PagedResult<TaskDto>>(response, ct);
    }

    public async Task<TaskDto?> GetTaskAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/tasks/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<TaskDto>(response, ct);
    }

    public async Task<TaskDto> CreateTaskAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/tasks", request, JsonOptions, ct);
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<TaskDto>(response, ct);
    }

    public async Task<bool> UpdateTaskAsync(int id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/tasks/{id}", request, JsonOptions, ct);
        return await SucceededOrNotFoundAsync(response, ct);
    }

    public async Task<bool> ChangeStatusAsync(int id, TaskItemStatus status, CancellationToken ct = default)
    {
        var body = new ChangeStatusRequest { Status = status };
        using var response = await http.PatchAsJsonAsync($"api/tasks/{id}/status", body, JsonOptions, ct);
        return await SucceededOrNotFoundAsync(response, ct);
    }

    public async Task<bool> DeleteTaskAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/tasks/{id}", ct);
        return await SucceededOrNotFoundAsync(response, ct);
    }

    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/projects", ct);
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<List<ProjectDto>>(response, ct);
    }

    // Метод домашнего задания недели 6; если его нет в вашем интерфейсе, он просто не используется
    public async Task<ProjectDto?> GetProjectAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/projects/{id}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<ProjectDto>(response, ct);
    }

    public async Task<ProjectDto> CreateProjectAsync(CreateProjectRequest request, CancellationToken ct = default)
    {
        using var response = await http.PostAsJsonAsync("api/projects", request, JsonOptions, ct);
        if (response.StatusCode == HttpStatusCode.Conflict)
        {
            // Контракт недели 6: повторное имя проекта = InvalidOperationException
            var problem = await ReadProblemAsync(response, ct);
            throw new InvalidOperationException(problem.Detail ?? problem.Title ?? "Project already exists.");
        }

        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<ProjectDto>(response, ct);
    }

    public async Task<DashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        using var response = await http.GetAsync("api/dashboard", ct);
        await EnsureSuccessAsync(response, ct);
        return await ReadAsync<DashboardDto>(response, ct);
    }

    public async Task<bool> UpdateProjectAsync(int id, UpdateProjectRequest request, CancellationToken ct = default)
    {
        using var response = await http.PutAsJsonAsync($"api/projects/{id}", request, JsonOptions, ct);
        await ThrowIfConflictAsync(response, ct);
        return await SucceededOrNotFoundAsync(response, ct);
    }

    public async Task<bool> DeleteProjectAsync(int id, CancellationToken ct = default)
    {
        using var response = await http.DeleteAsync($"api/projects/{id}", ct);
        await ThrowIfConflictAsync(response, ct);
        return await SucceededOrNotFoundAsync(response, ct);
    }

    private static async Task ThrowIfConflictAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode != HttpStatusCode.Conflict)
            return;

        var problem = await ReadProblemAsync(response, ct);
        throw new InvalidOperationException(problem.Detail ?? problem.Title ?? "Conflict.");
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken ct) =>
        await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct)
        ?? throw new ApiException((int)response.StatusCode, new ApiProblem { Title = "Empty response body." });

    // true = успех, false = 404; остальные ошибки -> ApiException
    private static async Task<bool> SucceededOrNotFoundAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            return false;

        await EnsureSuccessAsync(response, ct);
        return true;
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode)
            return;

        throw new ApiException((int)response.StatusCode, await ReadProblemAsync(response, ct));
    }

    private static async Task<ApiProblem> ReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var problem = new ApiProblem
        {
            Status = (int)response.StatusCode,
            Title = $"Request failed with status {(int)response.StatusCode}."
        };

        // Тело читаем только если сервер прислал ProblemDetails (у 401 тела нет)
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
            problem = await response.Content.ReadFromJsonAsync<ApiProblem>(JsonOptions, ct) ?? problem;

        return problem;
    }
}
