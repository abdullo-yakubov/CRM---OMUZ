using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace Admin.Services;

public sealed class AuthState(HttpClient http)
{
    public string? Token { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token); public string UserName { get; private set; } = "Администратор"; public IReadOnlyList<string> Roles { get; private set; } = [];
    public bool HasRole(string role) => Roles.Contains(role, StringComparer.Ordinal);
    public async Task<bool> LoginAsync(string userName, string password) { var response = await http.PostAsJsonAsync("api/v1/auth/login", new { userName, password }); if (!response.IsSuccessStatusCode) return false; Token = (await response.Content.ReadFromJsonAsync<TokenResponse>())?.AccessToken; return await ValidateRoleAsync(); }
    public async Task InitializeAsync() { try { var response = await http.PostAsJsonAsync("api/v1/auth/refresh", new { }); if (response.IsSuccessStatusCode) { Token = (await response.Content.ReadFromJsonAsync<TokenResponse>())?.AccessToken; await ValidateRoleAsync(); } } catch { Token = null; } }
    public async Task LogoutAsync() { try { using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/auth/logout") { Content = JsonContent.Create(new { }) }; Authorize(request); await http.SendAsync(request); } catch { } Token = null; Roles = []; }
    public void Authorize(HttpRequestMessage request) { if (Token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token); }
    private async Task<bool> ValidateRoleAsync() { if (Token is null) return false; using var request = new HttpRequestMessage(HttpMethod.Get, "api/v1/auth/me"); Authorize(request); using var response = await http.SendAsync(request); var info = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserInfo>() : null; if (info is null || !info.Roles.Any(x => x is "SuperAdmin" or "Admin")) { Token = null; Roles = []; return false; } UserName = info.UserName; Roles = info.Roles; return true; }
    private sealed record TokenResponse(string AccessToken, DateTimeOffset ExpiresAt); private sealed record UserInfo(string UserName, string[] Roles);
}
