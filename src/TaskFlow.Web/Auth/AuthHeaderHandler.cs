using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components;

namespace TaskFlow.Web.Auth;

public sealed class AuthHeaderHandler(TokenAuthStateProvider authState, NavigationManager navigation) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        // Сессия недели 7 (ключ taskflow.auth); просроченную GetSessionAsync уже удалил и вернул null
        var session = await authState.GetSessionAsync();
        if (session is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Токен просрочен или неверен: выходим и возвращаемся на эту же страницу после входа
            await authState.SignOutAsync();
            var returnUrl = Uri.EscapeDataString(navigation.ToBaseRelativePath(navigation.Uri));
            navigation.NavigateTo($"login?returnUrl={returnUrl}");
        }

        return response;
    }
}
