using System.Net;
using System.Net.Http.Json;
using TaskFlow.Api.Tests.Infrastructure;
using TaskFlow.Shared.Dtos;

namespace TaskFlow.Api.Tests;

public class TaskTagNamesApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    [Fact]
    public async Task CreateTask_WithTagNames_ReturnsTagsSorted()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var a = UniqueTag();
        var b = UniqueTag();

        var task = await CreateTaskAsync(client, [b, a]);

        Assert.Equal(new[] { a, b }.Order(), task.Tags);
    }

    [Fact]
    public async Task CreateTask_TagDiffersOnlyByCase_ReusesExistingTag()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueTag();
        await CreateTaskAsync(client, [name]);

        var second = await CreateTaskAsync(client, [name.ToUpperInvariant()]);

        Assert.Equal(name, Assert.Single(second.Tags));
        var tags = await client.GetFromJsonAsync<List<TagDto>>("/api/tags", TestJson.Options);
        Assert.Single(tags!, t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CreateTask_ElevenTags_Returns400()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var tags = Enumerable.Range(1, 11).Select(_ => UniqueTag()).ToArray();

        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Too many tags", tags });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTask_NewTagNames_ReplacesTags()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var task = await CreateTaskAsync(client, [UniqueTag()]);
        var replacement = UniqueTag();

        var response = await client.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = task.Title, tags = new[] { replacement } });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var saved = await client.GetFromJsonAsync<TaskDto>($"/api/tasks/{task.Id}", TestJson.Options);
        Assert.Equal([replacement], saved!.Tags);
    }

    [Fact]
    public async Task UpdateTask_WithoutTagsField_KeepsTags()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var name = UniqueTag();
        var task = await CreateTaskAsync(client, [name]);

        await client.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "Renamed" });

        var saved = await client.GetFromJsonAsync<TaskDto>($"/api/tasks/{task.Id}", TestJson.Options);
        Assert.Equal([name], saved!.Tags);
    }

    private static string UniqueTag() => $"t{Guid.NewGuid():N}"[..12];

    private static async Task<TaskDto> CreateTaskAsync(HttpClient client, string[] tags)
    {
        var response = await client.PostAsJsonAsync("/api/tasks", new { title = "Tagged", tags });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TaskDto>(TestJson.Options))!;
    }
}