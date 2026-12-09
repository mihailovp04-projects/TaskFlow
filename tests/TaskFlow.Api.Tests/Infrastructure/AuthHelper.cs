using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TaskFlow.Api.Tests.Infrastructure;

public static class AuthHelper
{
    public const string Password = "Passw0rd!";

    public static async Task<HttpClient> CreateAuthenticatedClientAsync(this TaskFlowApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = $"user-{Guid.NewGuid():N}@example.com";

        var register = await client.PostAsJsonAsync("/api/auth/register", new { email, password = Password });
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        login.EnsureSuccessStatusCode();

        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        return client;
    }

    private sealed record LoginResponse(string TokenType, string AccessToken, long ExpiresIn, string RefreshToken);
}