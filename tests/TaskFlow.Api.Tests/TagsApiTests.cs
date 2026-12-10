using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class TagsApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task CreateTag_NewName_Returns201WithLocation()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueName();

        var response = await client.PostAsJsonAsync("/api/tags", new { name });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var tag = await response.Content.ReadFromJsonAsync<TagDto>(TestJson.Options);
        Assert.Equal(name, tag!.Name);
    }

    [Fact]
    public async Task CreateTag_DuplicateName_Returns409()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueName();
        await CreateTagAsync(client, name);

        var response = await client.PostAsJsonAsync("/api/tags", new { name });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateTag_EmptyName_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.PostAsJsonAsync("/api/tags", new { name = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetTags_AfterCreate_ContainsNewTag()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var tag = await CreateTagAsync(client, UniqueName());

        var tags = await client.GetFromJsonAsync<List<TagDto>>("/api/tags", TestJson.Options);

        Assert.Contains(tags!, t => t.Id == tag.Id);
    }

    [Fact]
    public async Task GetTagById_UnknownId_Returns404()
    {
        var client = await factory.CreateAuthenticatedClientAsync();

        var response = await client.GetAsync("/api/tags/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SetTaskTags_ExistingTags_Returns204AndCountsTask()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var tag = await CreateTagAsync(client, UniqueName());
        var task = await CreateTaskAsync(client);

        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}/tags", new { tagIds = new[] { tag.Id } });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await client.GetFromJsonAsync<TagDto>($"/api/tags/{tag.Id}", TestJson.Options);
        Assert.Equal(1, saved!.TaskCount);
    }

    [Fact]
    public async Task SetTaskTags_UnknownTag_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(client);

        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}/tags", new { tagIds = new[] { 999999 } });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task SetTaskTags_OtherUsersTask_Returns404()
    {
        var anna = await factory.CreateAuthenticatedClientAsync();
        var mihai = await factory.CreateAuthenticatedClientAsync();
        var tag = await CreateTagAsync(anna, UniqueName());
        var task = await CreateTaskAsync(anna);

        var response = await mihai.PutAsJsonAsync($"/api/tasks/{task.Id}/tags", new { tagIds = new[] { tag.Id } });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string UniqueName() => $"tag-{Guid.NewGuid():N}";

    private static async Task<TagDto> CreateTagAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/tags", new { name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TagDto>(TestJson.Options))!;
    }

    private static async Task<TaskDto> CreateTaskAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Tagged task" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options))!;
    }
}