using System.Security.Claims;
using Application.Abstractions;

namespace Api.Services;

public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal User => accessor.HttpContext?.User ?? new ClaimsPrincipal();
    public Guid? UserId => Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"), out var id) ? id : null;
    public Guid? BranchId => Guid.TryParse(User.FindFirstValue("branch"), out var id) ? id : null;
    public bool IsSuperAdmin => User.IsInRole("SuperAdmin");
    public bool HasPermission(string permission) => IsSuperAdmin || User.HasClaim("permission", permission);
}
