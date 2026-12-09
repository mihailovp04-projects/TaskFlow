using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;

namespace TaskFlow.Api.Tests;

public class ProjectsApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task CreateProject_UniqueName_Returns201()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/projects", new { name = $"Project {Guid.NewGuid():N}" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task GetProjects_Authenticated_Returns200()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetProjectTasks_UnknownProject_Returns404()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/projects/999999/tasks");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}