using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskFlow.Api.Tests.Infrastructure;

namespace TaskFlow.Api.Tests;

public class HealthAndSecurityTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task Health_DatabaseAvailable_ReturnsHealthyJson()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        Assert.Equal("TaskFlowDbContext", body.GetProperty("checks")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task GetTasks_WithoutToken_Returns401()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}