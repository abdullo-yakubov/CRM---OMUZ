using Admin;
using Admin.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");
var configured = builder.Configuration["ApiBaseUrl"];
var api = string.IsNullOrWhiteSpace(configured) || configured == "/" ?
builder.HostEnvironment.BaseAddress : configured;
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(api) });
builder.Services.AddScoped<AuthState>();
builder.Services.AddScoped<ApiClient>();
var host = builder.Build();
await host.Services.GetRequiredService<AuthState>().InitializeAsync();
await host.RunAsync();
