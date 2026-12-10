using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using TaskFlow.Api.Tests.Infrastructure;

namespace TaskFlow.Api.Tests;

public class DiagnosticsApiTests(TaskFlowApiFactory factory) : IClassFixture<TaskFlowApiFactory>
{
    private HttpClient CreateEnabledClient() =>
        factory.WithWebHostBuilder(b => b.UseSetting("Diagnostics:Enabled", "true")).CreateClient();

    [Fact]
    public async Task GetLifetimes_DiagnosticsDisabled_Returns404()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/api/diagnostics/lifetimes");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetLifetimes_Enabled_ScopedSharedTransientDifferent()
    {
        var client = CreateEnabledClient();

        var response = await client.GetAsync("/api/diagnostics/lifetimes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var controller = json.RootElement.GetProperty("controller");
        var reporter = json.RootElement.GetProperty("reporter");
        Assert.Equal(controller.GetProperty("scoped").GetGuid(), reporter.GetProperty("scoped").GetGuid());
        Assert.Equal(controller.GetProperty("singleton").GetGuid(), reporter.GetProperty("singleton").GetGuid());
        Assert.NotEqual(controller.GetProperty("transient").GetGuid(), reporter.GetProperty("transient").GetGuid());
    }

    [Fact]
    public async Task Slow_ZeroSeconds_Returns200()
    {
        var client = CreateEnabledClient();

        var response = await client.GetAsync("/api/diagnostics/slow?seconds=0");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Boom_UnhandledException_Returns500ProblemDetailsWithoutStackTrace()
    {
        var client = CreateEnabledClient();

        var response = await client.GetAsync("/api/diagnostics/boom");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("DiagnosticsController.Boom", body);
        Assert.DoesNotContain("Test exception", body);
    }

    [Fact]
    public async Task Boom_ArgumentException_Returns400ProblemDetails()
    {
        var client = CreateEnabledClient();

        var response = await client.GetAsync("/api/diagnostics/boom?kind=argument");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Invalid argument", json.RootElement.GetProperty("title").GetString());
    }
}