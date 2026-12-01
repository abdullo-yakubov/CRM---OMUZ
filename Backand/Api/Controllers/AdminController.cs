using Application.Common;
using Domain.Entities;
using Infrastructure.Auth;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Route("api/v1/admin"), Authorize(Roles = "SuperAdmin,Admin")]
public sealed class AdminController(OmuzDbContext db, UserManager<ApplicationUser> users, RoleManager<ApplicationRole> roles) : ControllerBase
{
    [HttpGet("users")]
    public async Task<ActionResult> Users(int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var total = await db.Users.CountAsync(ct);
        var items = await db.Users.AsNoTracking().OrderBy(x => x.UserName).Skip((page - 1) * pageSize).Take(pageSize).Select(x => new { x.Id, x.UserName, x.Email, x.FirstName, x.LastName, x.IsActive, x.LockoutEnd }).ToListAsync(ct);
        return Ok(new { items, page, pageSize, totalCount = total, totalPages = (int)Math.Ceiling(total / (double)pageSize) });
    }

    [HttpPost("users")]
    public async Task<ActionResult> CreateUser(CreateUserRequest request, CancellationToken ct)
    {
        if (!User.IsInRole("SuperAdmin") && request.Roles.Any(x => x is "SuperAdmin" or "Admin"))
            throw new ForbiddenException("Only SuperAdmin can assign administrative roles.");
        var value = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FirstName = request.FirstName,
            LastName = request.LastName,
            EmailConfirmed = request.EmailConfirmed
        };
        var result = await users.CreateAsync(value, request.Password);
        if (!result.Succeeded)
            return ValidationProblem(new ValidationProblemDetails(result.Errors.GroupBy(x => x.Code).ToDictionary(x => x.Key, x => x.Select(e => e.Description).ToArray())));
        foreach (var role in request.Roles.Distinct())
        {
            if (!await roles.RoleExistsAsync(role))
                throw new NotFoundException($"Role {role} not found.");
            await users.AddToRoleAsync(value, role);
        }
        foreach (var branch in request.BranchIds.Distinct()) db.UserBranches.Add(new UserBranch { UserId = value.Id, BranchId = branch });
        await db.SaveChangesAsync(ct); return Created($"/api/v1/admin/users/{value.Id}",
        new { value.Id });
    }

    [HttpPost("users/{id:guid}/block")]
    public async Task<IActionResult> Block(Guid id)
    {
        var value = await users.FindByIdAsync(id.ToString()) ??
        throw new NotFoundException("User not found.");
        value.IsActive = false; await users.UpdateAsync(value);
        return NoContent();
    }

    [HttpGet("roles")]
    public async Task<ActionResult> Roles(int page = 1,
    int pageSize = 50,
    CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Roles.AsNoTracking().OrderBy(x => x.Name);
        var total = await query.CountAsync(ct); var items = await query.Skip((page - 1) * pageSize).Take(pageSize).Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        return Ok(new
        {
            items,
            page,
            pageSize,
            totalCount = total,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    [HttpPost("roles"), Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> CreateRole(CreateRoleRequest request, CancellationToken ct)
    {
        if (await roles.RoleExistsAsync(request.Name)) throw new ConflictException("Role already exists.");
        var role = new ApplicationRole { Name = request.Name };
        var result = await roles.CreateAsync(role); if (!result.Succeeded)
            throw new ConflictException(string.Join("; ", result.Errors.Select(x => x.Description)));
        var ids = await db.Permissions.Where(x => request.Permissions.Contains(x.Name)).Select(x => x.Id).ToListAsync(ct);
        foreach (var id in ids) db.RolePermissions.Add(new RolePermission
        {
            RoleId = role.Id.ToString(),
            PermissionId = id
        });
        await db.SaveChangesAsync(ct); return Ok(new { role.Id, role.Name });
    }

    [HttpGet("audit")]
    public async Task<ActionResult> Audit(int page = 1, int pageSize = 50, string? entityType = null, CancellationToken ct = default)
    { var q = db.AuditLogs.AsNoTracking(); if (!string.IsNullOrWhiteSpace(entityType)) q = q.Where(x => x.EntityType == entityType); var total = await q.CountAsync(ct); var items = await q.OrderByDescending(x => x.CreatedAt).Skip((Math.Max(page, 1) - 1) * Math.Clamp(pageSize, 1, 100)).Take(Math.Clamp(pageSize, 1, 100)).ToListAsync(ct); return Ok(new { items, page, pageSize, totalCount = total }); }

    [HttpGet("settings")]
    public async Task<ActionResult> Settings(int page = 1,
    int pageSize = 50,
    string? search = null,
     CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.SystemSettings.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Key.Contains(search) || (x.Description != null && x.Description.Contains(search)));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.Key).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return Ok(new
        {
            items,
            page,
            pageSize,
            totalCount = total,
            totalPages = (int)Math.Ceiling(total / (double)pageSize)
        });
    }

    [HttpPost("settings"), Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult> CreateSetting(SystemSetting request, CancellationToken ct)
    {
        if (await db.SystemSettings.AnyAsync(x => x.Key == request.Key, ct))
            throw new ConflictException("Setting key already exists.");
        request.Id = Guid.NewGuid();
        db.SystemSettings.Add(request);
        await db.SaveChangesAsync(ct);
        return Ok(request);
    }

    public sealed record CreateUserRequest(string Email, string Password, string FirstName, string LastName, bool EmailConfirmed, string[] Roles, Guid[] BranchIds);
    public sealed record CreateRoleRequest(string Name, string[] Permissions);
}
