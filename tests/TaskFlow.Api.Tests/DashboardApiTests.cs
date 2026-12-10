using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class DashboardApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task GetDashboard_NoToken_Returns401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/dashboard");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetDashboard_NewUser_ReturnsZerosForAllCards()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var dashboard = await GetDashboardAsync(client);

        Assert.Equal(0, dashboard.Total);
        Assert.Equal(3, dashboard.ByStatus.Count);
        Assert.All(dashboard.ByStatus.Values, count => Assert.Equal(0, count));
        Assert.Equal(4, dashboard.ByPriority.Count);
        Assert.All(dashboard.ByPriority.Values, count => Assert.Equal(0, count));
        Assert.Equal(0, dashboard.Overdue);
        Assert.Empty(dashboard.OverdueTasks);
    }

    [Fact]
    public async Task GetDashboard_TasksInDifferentStates_CountsByStatusAndPriority()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        await CreateTaskAsync(client, "Todo task", "High");
        var started = await CreateTaskAsync(client, "Started task", "Low");
        var done = await CreateTaskAsync(client, "Done task", "High");
        await ChangeStatusAsync(client, started.Id, "InProgress");
        await ChangeStatusAsync(client, done.Id, "Done");

        var dashboard = await GetDashboardAsync(client);

        Assert.Equal(3, dashboard.Total);
        Assert.Equal(1, dashboard.ByStatus["Todo"]);
        Assert.Equal(1, dashboard.ByStatus["InProgress"]);
        Assert.Equal(1, dashboard.ByStatus["Done"]);
        Assert.Equal(2, dashboard.ByPriority["High"]);
        Assert.Equal(1, dashboard.ByPriority["Low"]);
        Assert.Equal(0, dashboard.ByPriority["Critical"]);
    }

    [Fact]
    public async Task GetDashboard_OverdueTasks_OldestFirstAndDoneExcluded()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var threeDays = await CreateTaskAsync(client, "Three days late", "Medium");
        var fiveDays = await CreateTaskAsync(client, "Five days late", "Medium");
        var finished = await CreateTaskAsync(client, "Late but done", "Medium");
        await SetDueDateAsync(client, threeDays, DateTime.UtcNow.AddDays(-3));
        await SetDueDateAsync(client, fiveDays, DateTime.UtcNow.AddDays(-5));
        await SetDueDateAsync(client, finished, DateTime.UtcNow.AddDays(-1));
        await ChangeStatusAsync(client, finished.Id, "Done");

        var dashboard = await GetDashboardAsync(client);

        Assert.Equal(2, dashboard.Overdue);
        Assert.Equal([fiveDays.Id, threeDays.Id], dashboard.OverdueTasks.Select(t => t.Id));
        Assert.All(dashboard.OverdueTasks, t => Assert.True(t.IsOverdue));
    }

    [Fact]
    public async Task GetDashboard_OtherUserHasTasks_CountsOnlyOwnTasks()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        await CreateTaskAsync(anna, "Anna task", "High");
        await CreateTaskAsync(anna, "Anna task 2", "Low");

        var dashboard = await GetDashboardAsync(mihai);

        Assert.Equal(0, dashboard.Total);
    }

    private static async Task<DashboardDto> GetDashboardAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<DashboardDto>("/api/dashboard", TestJson.Options))!;

    private static async Task<TaskDto> CreateTaskAsync(HttpClient client, string title, string priority)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title, priority });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options))!;
    }

    private static async Task ChangeStatusAsync(HttpClient client, int id, string status)
    {
        var response = await client.PatchAsJsonAsync($"/api/tasks/{id}/status", new { status });
        response.EnsureSuccessStatusCode();
    }

    private static async Task SetDueDateAsync(HttpClient client, TaskDto task, DateTime dueDate)
    {
        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}",
            new { title = task.Title, priority = task.Priority.ToString(), dueDate });
        response.EnsureSuccessStatusCode();
    }
}