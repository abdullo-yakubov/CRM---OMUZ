using Domain.Entities;
using Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

public sealed class DatabaseSeeder(OmuzDbContext db, RoleManager<ApplicationRole> roles, UserManager<ApplicationUser> users)
{
    public static readonly string[] RoleNames = ["SuperAdmin", "Admin", "Director", "Manager", "Teacher", "Employee", "Student", "Parent"];
    public static readonly string[] PermissionNames = ["Dashboard.Read", "Students.Read", "Students.Create", "Students.Edit", "Students.Delete", "Groups.Read", "Groups.Edit", "Groups.OverrideCapacity", "Courses.Read", "Courses.Edit", "Schedules.Read", "Schedules.Edit", "Attendance.Read", "Attendance.Edit", "Grades.Read", "Grades.Edit", "Awards.Read", "Awards.Edit", "Employees.Read", "Employees.Edit", "Payments.Read", "Payments.Edit", "Reports.Read", "Reports.Export", "Notifications.Read", "Notifications.Send", "Admin.Users", "Admin.Roles", "Admin.Audit", "Branches.Manage"];

    public async Task SeedAsync(CancellationToken ct = default)
    {
        if (!await db.BranchesSet.AnyAsync(ct))
            db.BranchesSet.Add(new Branch { Name = "Главный филиал", Code = "MAIN", Address = "Требует настройки", TimeZone = "Asia/Samarkand" });
        foreach (var name in RoleNames) if (!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new ApplicationRole { Name = name });
        foreach (var name in PermissionNames) if (!await db.Permissions.AnyAsync(x => x.Name == name, ct)) db.Permissions.Add(new Permission { Name = name });
        await db.SaveChangesAsync(ct);
        var superRole = await roles.FindByNameAsync("SuperAdmin") ?? throw new InvalidOperationException("SuperAdmin role missing.");
        var permissionIds = await db.Permissions.Select(x => x.Id).ToListAsync(ct);
        foreach (var id in permissionIds) if (!await db.RolePermissions.AnyAsync(x => x.RoleId == superRole.Id.ToString() && x.PermissionId == id, ct)) db.RolePermissions.Add(new RolePermission { RoleId = superRole.Id.ToString(), PermissionId = id });
        var email = Environment.GetEnvironmentVariable("SEED_ADMIN_EMAIL") ?? "admin@omuz.local";
        var password = Environment.GetEnvironmentVariable("SEED_ADMIN_PASSWORD");
        var resetPassword = bool.TryParse(Environment.GetEnvironmentVariable("SEED_ADMIN_RESET_PASSWORD"), out var reset) && reset;
        var admin = await users.FindByEmailAsync(email);
        if (admin is null && !string.IsNullOrWhiteSpace(password))
        {
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = "System", LastName = "Administrator" };
            var result = await users.CreateAsync(admin, password); if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
        }
        else if (admin is not null && resetPassword && !string.IsNullOrWhiteSpace(password))
        {
            var token = await users.GeneratePasswordResetTokenAsync(admin);
            var result = await users.ResetPasswordAsync(admin, token, password); if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
            admin.IsActive = true; admin.LockoutEnd = null; admin.AccessFailedCount = 0; admin.EmailConfirmed = true;
            await users.UpdateAsync(admin);
        }
        if (admin is not null && !await users.IsInRoleAsync(admin, "SuperAdmin")) await users.AddToRoleAsync(admin, "SuperAdmin");
        var branchId = await db.BranchesSet.OrderBy(x => x.CreatedAt).Select(x => x.Id).FirstAsync(ct);
        var resetRoleUsers = bool.TryParse(Environment.GetEnvironmentVariable("SEED_ROLE_USERS_RESET_PASSWORD"), out var resetUsers) && resetUsers;
        await EnsureRoleUserAsync(Environment.GetEnvironmentVariable("SEED_ADMIN_USER_EMAIL"), Environment.GetEnvironmentVariable("SEED_ADMIN_USER_PASSWORD"), "Admin", branchId, resetRoleUsers, ct);
        await EnsureRoleUserAsync(Environment.GetEnvironmentVariable("SEED_MANAGER_EMAIL"), Environment.GetEnvironmentVariable("SEED_MANAGER_PASSWORD"), "Manager", branchId, resetRoleUsers, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task EnsureRoleUserAsync(string? email, string? password, string role, Guid branchId, bool resetPassword, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        var value = await users.FindByEmailAsync(email);
        if (value is null)
        {
            value = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FirstName = role, LastName = "User", IsActive = true };
            var created = await users.CreateAsync(value, password); if (!created.Succeeded) throw new InvalidOperationException(string.Join("; ", created.Errors.Select(x => x.Description)));
        }
        else if (resetPassword)
        {
            var token = await users.GeneratePasswordResetTokenAsync(value);
            var changed = await users.ResetPasswordAsync(value, token, password); if (!changed.Succeeded) throw new InvalidOperationException(string.Join("; ", changed.Errors.Select(x => x.Description)));
        }
        value.IsActive = true; value.LockoutEnd = null; value.AccessFailedCount = 0; value.EmailConfirmed = true;
        await users.UpdateAsync(value);
        if (!await users.IsInRoleAsync(value, role)) await users.AddToRoleAsync(value, role);
        if (!await db.UserBranches.AnyAsync(x => x.UserId == value.Id && x.BranchId == branchId, ct)) db.UserBranches.Add(new UserBranch { UserId = value.Id, BranchId = branchId });
    }
}
