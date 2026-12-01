using System.Security.Claims;
using Application.Abstractions;
using Application.Dto;
using Domain.Entities;
using Infrastructure.Auth;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Route("api/v1/auth")]
public sealed class AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, OmuzDbContext db, ITokenService tokens) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<object>> Login(LoginRequest request, CancellationToken ct)
    {
        var user = await users.FindByNameAsync(request.UserName) ?? await users.FindByEmailAsync(request.UserName);
        var result = user is null ? Microsoft.AspNetCore.Identity.SignInResult.Failed : await signIn.CheckPasswordSignInAsync(user, request.Password, true);
        db.LoginHistories.Add(new LoginHistory { UserId = user?.Id, UserName = request.UserName, IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(), UserAgent = Request.Headers.UserAgent.ToString(), Succeeded = result.Succeeded });
        await db.SaveChangesAsync(ct);
        if (!result.Succeeded || user is null || !user.IsActive) return Unauthorized(new ProblemDetails { Title = "Invalid credentials or account unavailable", Status = 401 });
        var auth = await BuildTokens(user, null, ct); SetRefreshCookie(auth.RefreshToken, auth.ExpiresAt.AddDays(14));
        return Ok(new { auth.AccessToken, auth.ExpiresAt });
    }

    [HttpGet("registration-options"), AllowAnonymous]
    public async Task<ActionResult> RegistrationOptions(CancellationToken ct)
    {
        var branches = await db.BranchesSet.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name, x.Code }).ToListAsync(ct);
        return Ok(branches);
    }

    [HttpPost("register"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult> Register(RegisterRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["name"] = ["First name and last name are required."] }));
        if (!await db.BranchesSet.AnyAsync(x => x.Id == request.BranchId && x.IsActive, ct))
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]> { ["branchId"] = ["Select an active branch."] }));
        if (await users.FindByEmailAsync(email) is not null)
            return Conflict(new ProblemDetails { Status = 409, Title = "Account already exists", Detail = "An account with this email already exists." });

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = false, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim() };
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
        {
            await transaction.RollbackAsync(ct);
            return ValidationProblem(new ValidationProblemDetails(created.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray())));
        }
        await users.AddToRoleAsync(user, "Student");
        db.UserBranches.Add(new UserBranch { UserId = user.Id, BranchId = request.BranchId });
        db.StudentsSet.Add(new Student { UserId = user.Id, FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(), Email = email, Phone = request.Phone?.Trim(), BranchId = request.BranchId, CreatedBy = user.Id });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Created("/api/v1/auth/login", new { message = "Registration completed. You can now sign in." });
    }

    [HttpPost("refresh"), AllowAnonymous, EnableRateLimiting("auth")]
    public async Task<ActionResult<object>> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var value = request.RefreshToken ?? Request.Cookies["omuz_refresh"];
        if (string.IsNullOrWhiteSpace(value)) return Unauthorized();
        var auth = await tokens.RotateAsync(value, ct); if (auth is null) { DeleteCookie(); return Unauthorized(); }
        SetRefreshCookie(auth.RefreshToken, DateTimeOffset.UtcNow.AddDays(14)); return Ok(new { auth.AccessToken, auth.ExpiresAt });
    }

    [HttpPost("session"), AllowAnonymous]
    public async Task<ActionResult<object>> Session(CancellationToken ct)
    {
        var value = Request.Cookies["omuz_refresh"];
        if (string.IsNullOrWhiteSpace(value)) return NoContent();
        var auth = await tokens.RotateAsync(value, ct);
        if (auth is null) { DeleteCookie(); return NoContent(); }
        SetRefreshCookie(auth.RefreshToken, DateTimeOffset.UtcNow.AddDays(14));
        return Ok(new { auth.AccessToken, auth.ExpiresAt });
    }

    [HttpPost("logout"), Authorize]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        var value = request.RefreshToken ?? Request.Cookies["omuz_refresh"]; if (!string.IsNullOrWhiteSpace(value)) await tokens.RevokeAsync(value, ct); DeleteCookie(); return NoContent();
    }

    [HttpGet("me"), Authorize]
    public async Task<ActionResult<UserInfoDto>> Me(CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub"); if (!Guid.TryParse(idText, out var id)) return Unauthorized();
        var user = await users.FindByIdAsync(id.ToString()); if (user is null) return Unauthorized();
        var roles = await users.GetRolesAsync(user); var roleIds = await db.Roles.Where(x => roles.Contains(x.Name!)).Select(x => x.Id.ToString()).ToListAsync(ct);
        var permissions = await (from rp in db.RolePermissions join p in db.Permissions on rp.PermissionId equals p.Id where roleIds.Contains(rp.RoleId) select p.Name).Distinct().ToListAsync(ct);
        var branches = await db.UserBranches.Where(x => x.UserId == id).Select(x => x.BranchId).ToListAsync(ct);
        return Ok(new UserInfoDto(id, user.UserName!, user.Email, roles.ToList(), permissions, branches));
    }

    private async Task<AuthTokens> BuildTokens(ApplicationUser user, Guid? family, CancellationToken ct)
    {
        var roles = await users.GetRolesAsync(user); var roleIds = await db.Roles.Where(x => roles.Contains(x.Name!)).Select(x => x.Id.ToString()).ToListAsync(ct);
        var permissions = await (from rp in db.RolePermissions join p in db.Permissions on rp.PermissionId equals p.Id where roleIds.Contains(rp.RoleId) select p.Name).Distinct().ToListAsync(ct);
        var branches = await db.UserBranches.Where(x => x.UserId == user.Id).Select(x => x.BranchId).ToListAsync(ct);
        return await tokens.CreateAsync(user.Id, user.UserName!, roles, permissions, branches, family, ct);
    }
    private void SetRefreshCookie(string token, DateTimeOffset expires) => Response.Cookies.Append("omuz_refresh", token, new CookieOptions { HttpOnly = true, Secure = !HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment(), SameSite = SameSiteMode.Strict, Expires = expires, Path = "/api/v1/auth" });
    private void DeleteCookie() => Response.Cookies.Delete("omuz_refresh", new CookieOptions { Path = "/api/v1/auth" });
}
