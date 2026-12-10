using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class ProjectsApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task CreateProject_UniqueName_Returns201()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/projects", new { name = UniqueName() });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task CreateProject_EmptyName_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/projects", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateProject_DuplicateNameSameUser_Returns409()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueName();
        await CreateProjectAsync(client, name);

        var response = await client.PostAsJsonAsync("/api/projects", new { name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CreateProject_SameNameOtherUser_Returns201()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueName();
        await CreateProjectAsync(anna, name);

        var response = await mihai.PostAsJsonAsync("/api/projects", new { name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task GetProjects_OtherUserHasProject_DoesNotReturnIt()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(anna);

        var list = await mihai.GetFromJsonAsync<List<ProjectDto>>("/api/projects", TestJson.Options);

        Assert.DoesNotContain(list!, p => p.Id == project.Id);
    }

    [Fact]
    public async Task GetProjects_ProjectWithTask_ReturnsTaskCount()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client);
        await CreateTaskAsync(client, project.Id);

        var list = await client.GetFromJsonAsync<List<ProjectDto>>("/api/projects", TestJson.Options);

        Assert.Equal(1, list!.Single(p => p.Id == project.Id).TaskCount);
    }

    [Fact]
    public async Task GetProjectById_OtherUsersProject_Returns404()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(anna);

        var response = await mihai.GetAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetProjectTasks_UnknownProject_Returns404()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/projects/999999/tasks");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProject_ValidRequest_Returns204AndSavesName()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client);
        var newName = UniqueName();

        var response = await client.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = newName });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await client.GetFromJsonAsync<ProjectDto>($"/api/projects/{project.Id}", TestJson.Options);
        Assert.Equal(newName, saved!.Name);
    }

    [Fact]
    public async Task UpdateProject_OtherUsersProject_Returns404()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(anna);

        var response = await mihai.PutAsJsonAsync($"/api/projects/{project.Id}", new { name = UniqueName() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateProject_NameOfAnotherOwnProject_Returns409()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var first = await CreateProjectAsync(client);
        var second = await CreateProjectAsync(client);

        var response = await client.PutAsJsonAsync($"/api/projects/{second.Id}", new { name = first.Name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteProject_EmptyProject_Returns204()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client);

        var response = await client.DeleteAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var after = await client.GetAsync($"/api/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    [Fact]
    public async Task DeleteProject_WithTasks_Returns409AndKeepsProject()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(client);
        await CreateTaskAsync(client, project.Id);

        var response = await client.DeleteAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var after = await client.GetAsync($"/api/projects/{project.Id}");
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task DeleteProject_OtherUsersProject_Returns404()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(anna);

        var response = await mihai.DeleteAsync($"/api/projects/{project.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateTask_OtherUsersProject_Returns400()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var project = await CreateProjectAsync(anna);

        var response = await mihai.PostAsJsonAsync("/api/tasks", new { title = "Not mine", projectId = project.Id });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static string UniqueName() => $"Project {Guid.NewGuid():N}";

    private static async Task<ProjectDto> CreateProjectAsync(HttpClient client, string? name = null)
    {
        var response = await client.PostAsJsonAsync("/api/projects", new { name = name ?? UniqueName() });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProjectDto>(TestJson.Options))!;
    }

    private static async Task CreateTaskAsync(HttpClient client, int projectId)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Task in project", projectId });
        response.EnsureSuccessStatusCode();
    }
}