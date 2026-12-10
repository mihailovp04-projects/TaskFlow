using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class TaskListApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task GetTasks_25TasksSecondPageOf10_Returns10ItemsAndTotal25()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        for (var i = 1; i <= 25; i++)
            await CreateTaskAsync(client, $"Task {i:00}", "Medium");

        var page = await GetPageAsync(client, "?page=2&pageSize=10");

        Assert.Equal(10, page.Items.Count);
        Assert.Equal(25, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(3, page.TotalPages);
    }

    [Fact]
    public async Task GetTasks_PageSizeAboveMaximum_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/tasks?pageSize=500");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_DefaultOrder_SortsByDueDateThenPriorityWithoutDueDateLast()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var today = DateTime.UtcNow.Date;
        var noDueDate = await CreateTaskAsync(client, "No due date", "Critical");
        var laterLow = await CreateTaskAsync(client, "Later low", "Low", today.AddDays(5));
        var soon = await CreateTaskAsync(client, "Soon", "Low", today.AddDays(2));
        var laterCritical = await CreateTaskAsync(client, "Later critical", "Critical", today.AddDays(5));

        var page = await GetPageAsync(client, "");

        Assert.Equal(
            [soon.Id, laterCritical.Id, laterLow.Id, noDueDate.Id],
            page.Items.Select(t => t.Id));
    }

    [Fact]
    public async Task GetTasks_StatusAndPriorityFilters_ReturnsOnlyTasksMatchingBoth()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var match = await CreateTaskAsync(client, "High in progress", "High");
        var highTodo = await CreateTaskAsync(client, "High todo", "High");
        var lowInProgress = await CreateTaskAsync(client, "Low in progress", "Low");
        await StartAsync(client, match.Id);
        await StartAsync(client, lowInProgress.Id);

        var page = await GetPageAsync(client, "?status=InProgress&priority=High");

        var single = Assert.Single(page.Items);
        Assert.Equal(match.Id, single.Id);
        Assert.NotEqual(highTodo.Id, single.Id);
    }

    [Fact]
    public async Task GetTasks_SearchBySubstring_FindsTitleAndDescription()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var byTitle = await CreateTaskAsync(client, "Quarterly report", "Medium");
        var byDescription = await CreateTaskAsync(client, "Send email", "Medium", description: "attach the report");
        await CreateTaskAsync(client, "Buy milk", "Low");

        var page = await GetPageAsync(client, "?search=report");

        Assert.Equal(2, page.TotalCount);
        Assert.Contains(page.Items, t => t.Id == byTitle.Id);
        Assert.Contains(page.Items, t => t.Id == byDescription.Id);
    }

    private static async Task<PagedResult<TaskDto>> GetPageAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<PagedResult<TaskDto>>("/api/tasks" + query, TestJson.Options))!;

    private static async Task<TaskDto> CreateTaskAsync(
        HttpClient client, string title, string priority, DateTime? dueDate = null, string? description = null)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title, priority, dueDate, description });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options))!;
    }

    private static async Task StartAsync(HttpClient client, int id)
    {
        var response = await client.PatchAsJsonAsync($"/api/tasks/{id}/status", new { status = "InProgress" });
        response.EnsureSuccessStatusCode();
    }
}