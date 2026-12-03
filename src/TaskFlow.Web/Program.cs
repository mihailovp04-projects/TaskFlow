using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TaskFlow.Web;
using TaskFlow.Web.Auth;
using TaskFlow.Web.Services;
using TaskFlow.Web.State;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"];
var apiBaseAddress = string.IsNullOrWhiteSpace(apiBaseUrl)
    ? new Uri(builder.HostEnvironment.BaseAddress)
    : new Uri(apiBaseUrl);

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

builder.Services.AddTransient<AuthHeaderHandler>();
builder.Services
    .AddHttpClient<ITaskApiClient, HttpTaskApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<AuthHeaderHandler>();

builder.Services.AddSingleton<LocalStorageService>();
builder.Services.AddScoped<BrowserDialogService>();
builder.Services.AddScoped<ToastService>();
builder.Services.AddScoped<AppState>();
builder.Services.AddScoped<ThemeState>();

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<TokenAuthStateProvider>();
builder.Services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<TokenAuthStateProvider>());

builder.Services.AddScoped(sp => new AuthService(
    new HttpClient { BaseAddress = apiBaseAddress },
    sp.GetRequiredService<TokenAuthStateProvider>()));

await builder.Build().RunAsync();