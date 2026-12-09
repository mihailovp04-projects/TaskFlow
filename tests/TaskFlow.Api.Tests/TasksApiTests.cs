using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Domain.Enums;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class TasksApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task CreateTask_ValidRequest_Returns201WithLocation()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Prepare demo", priority = (int)TaskPriority.High });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options);
        Assert.Equal("Prepare demo", created!.Title);
        Assert.Equal(TaskPriority.High, created.Priority);
        Assert.Equal(TaskItemStatus.Todo, created.Status);

        var fetched = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
    }

    [Fact]
    public async Task CreateTask_EmptyTitle_Returns400WithTitleError()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "", priority = (int)TaskPriority.Low });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, key => key.Equals("Title", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateTask_DueDateInPast_Returns400WithDueDateError()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Too late", priority = (int)TaskPriority.Low, dueDate = DateTime.UtcNow.AddDays(-2) });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(problem!.Errors.Keys, key => key.Equals("DueDate", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetTaskById_UnknownId_Returns404ProblemDetails()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/tasks/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ChangeStatus_TodoToInProgress_Returns204AndUpdatesStatus()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(client, "Start me");

        var response = await client.PatchAsJsonAsync($"/api/tasks/{task.Id}/status", new { status = (int)TaskItemStatus.InProgress });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var updated = await client.GetFromJsonAsync<TaskDto>($"/api/tasks/{task.Id}", TestJson.Options);
        Assert.Equal(TaskItemStatus.InProgress, updated!.Status);
    }

    [Fact]
    public async Task ChangeStatus_DoneToInProgress_Returns409()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(client, "Already finished");
        var done = await client.PatchAsJsonAsync($"/api/tasks/{task.Id}/status", new { status = (int)TaskItemStatus.Done });
        done.EnsureSuccessStatusCode();

        var response = await client.PatchAsJsonAsync($"/api/tasks/{task.Id}/status", new { status = (int)TaskItemStatus.InProgress });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task GetTaskById_TaskOfAnotherUser_Returns404()
    {
        var owner = await factory.CreateAuthenticatedClientAsync();
        var stranger = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(owner, "Private task");

        var response = await stranger.GetAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetTasks_TwoUsers_ReturnsOnlyOwnTasks()
    {
        var alice = await factory.CreateAuthenticatedClientAsync();
        var bob = await factory.CreateAuthenticatedClientAsync();
        await CreateTaskAsync(alice, "Alice 1");
        await CreateTaskAsync(alice, "Alice 2");
        await CreateTaskAsync(bob, "Bob 1");

        var page = await alice.GetFromJsonAsync<JsonElement>("/api/tasks?page=1&pageSize=20");

        Assert.Equal(2, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task DeleteTask_OwnTask_Returns204ThenGetReturns404()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(client, "Delete me");

        var delete = await client.DeleteAsync($"/api/tasks/{task.Id}");
        var get = await client.GetAsync($"/api/tasks/{task.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    private static async Task<TaskDto> CreateTaskAsync(HttpClient client, string title)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title, priority = (int)TaskPriority.Medium });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options))!;
    }
}