using Manager;
using Manager.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
var b = WebAssemblyHostBuilder.CreateDefault(args); b.RootComponents.Add<App>("#app"); b.RootComponents.Add<HeadOutlet>("head::after"); var configured = b.Configuration["ApiBaseUrl"]; var api = string.IsNullOrWhiteSpace(configured) || configured == "/" ? b.HostEnvironment.BaseAddress : configured; b.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(api) }); b.Services.AddScoped<AuthState>(); b.Services.AddScoped<ApiClient>(); var host = b.Build(); await host.Services.GetRequiredService<AuthState>().InitializeAsync(); await host.RunAsync();
