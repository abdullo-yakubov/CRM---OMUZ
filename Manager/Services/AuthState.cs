using System.Net.Http.Headers;
using System.Net.Http.Json;
namespace Manager.Services;

public sealed class AuthState(HttpClient http)
{
    public string? Token { get; private set; }
    public bool IsAuthenticated => Token is not null;
    public string UserName { get; private set; } = "Менеджер";
    public IReadOnlyList<string> Roles { get; private set; } = [];
    public bool CanEdit => Roles.Contains("Manager", StringComparer.Ordinal);
    public async Task<bool> LoginAsync(string userName,string password){var r=await http.PostAsJsonAsync("api/v1/auth/login",new{userName,password});if(!r.IsSuccessStatusCode)return false;Token=(await r.Content.ReadFromJsonAsync<TokenResponse>())?.AccessToken;return await ValidateRoleAsync();}
    public async Task InitializeAsync(){try{var r=await http.PostAsJsonAsync("api/v1/auth/refresh",new{});if(r.IsSuccessStatusCode){Token=(await r.Content.ReadFromJsonAsync<TokenResponse>())?.AccessToken;await ValidateRoleAsync();}}catch{Token=null;Roles=[];}}
    public void Authorize(HttpRequestMessage r){if(Token is not null)r.Headers.Authorization=new AuthenticationHeaderValue("Bearer",Token);}
    public async Task LogoutAsync(){try{using var r=new HttpRequestMessage(HttpMethod.Post,"api/v1/auth/logout"){Content=JsonContent.Create(new{})};Authorize(r);await http.SendAsync(r);}catch{}Token=null;Roles=[];}
    private async Task<bool> ValidateRoleAsync(){if(Token is null)return false;using var r=new HttpRequestMessage(HttpMethod.Get,"api/v1/auth/me");Authorize(r);using var response=await http.SendAsync(r);var info=response.IsSuccessStatusCode?await response.Content.ReadFromJsonAsync<UserInfo>():null;if(info is null||!info.Roles.Any(x=>x is "Director" or "Manager")){Token=null;Roles=[];return false;}UserName=info.UserName;Roles=info.Roles;return true;}
    private sealed record TokenResponse(string AccessToken,DateTimeOffset ExpiresAt);
    private sealed record UserInfo(string UserName,string[] Roles);
}
