using Application.Abstractions;
using Application.Common;
using Application.Dto;
using Domain.Entities;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Authorize]
public sealed class ResourcesController(OmuzDbContext db, ICurrentUser user) : ControllerBase
{
    [HttpGet("api/v1/courses")]
    public async Task<ActionResult<PageResult<Course>>> Courses(int page = 1, int pageSize = 20, Guid? branchId = null, CancellationToken ct = default)
    {
        var q = Scope(db.CoursesSet.AsNoTracking()); if (branchId.HasValue) q = q.Where(x => x.BranchId == branchId); return Ok(await Page(q.OrderBy(x => x.Name), page, pageSize, ct));
    }
    [HttpPost("api/v1/courses"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Course>> CreateCourse(Course value, CancellationToken ct) { EnsureBranch(value.BranchId); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.CoursesSet.Add(value); await db.SaveChangesAsync(ct); return Created($"/api/v1/courses/{value.Id}", value); }

    [HttpGet("api/v1/employees")]
    public async Task<ActionResult<PageResult<Employee>>> Employees(int page = 1, int pageSize = 20, CancellationToken ct = default) => Ok(await Page(Scope(db.EmployeesSet.AsNoTracking()).OrderBy(x => x.LastName), page, pageSize, ct));
    [HttpPost("api/v1/employees"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Employee>> CreateEmployee(Employee value, CancellationToken ct) { EnsureBranch(value.BranchId); if (value.Salary < 0) throw new ConflictException("Salary cannot be negative."); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.EmployeesSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/teachers")]
    public async Task<ActionResult<PageResult<Teacher>>> Teachers(int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        var allowedEmployees = Scope(db.EmployeesSet).Select(x => x.Id); return Ok(await Page(db.TeachersSet.AsNoTracking().Where(x => allowedEmployees.Contains(x.EmployeeId)).OrderBy(x => x.Id), page, pageSize, ct));
    }
    [HttpPost("api/v1/teachers"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Teacher>> CreateTeacher(Teacher value, CancellationToken ct) { var employee = await Scope(db.EmployeesSet).AnyAsync(x => x.Id == value.EmployeeId, ct); if (!employee) throw new NotFoundException("Employee not found."); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.TeachersSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/branches")]
    public async Task<ActionResult<PageResult<Branch>>> Branches(int page = 1, int pageSize = 20, CancellationToken ct = default)
    { var q = user.IsSuperAdmin ? db.BranchesSet.AsNoTracking() : db.BranchesSet.AsNoTracking().Where(x => x.Id == user.BranchId); return Ok(await Page(q.OrderBy(x => x.Name), page, pageSize, ct)); }
    [HttpPost("api/v1/branches"), Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<Branch>> CreateBranch(Branch value, CancellationToken ct) { if (await db.BranchesSet.AnyAsync(x => x.Code == value.Code, ct)) throw new ConflictException("Branch code already exists."); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.BranchesSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/departments")]
    public async Task<ActionResult<PageResult<Department>>> Departments(int page = 1, int pageSize = 20, CancellationToken ct = default) => Ok(await Page(Scope(db.Departments.AsNoTracking()).OrderBy(x => x.Name), page, pageSize, ct));
    [HttpPost("api/v1/departments"), Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<Department>> CreateDepartment(Department value, CancellationToken ct) { EnsureBranch(value.BranchId); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.Departments.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/awards")]
    public async Task<ActionResult<PageResult<Award>>> Awards(int page = 1, int pageSize = 20, Guid? studentId = null, CancellationToken ct = default)
    { var students = Scope(db.StudentsSet).Select(x => x.Id); var q = db.AwardsSet.AsNoTracking().Where(x => students.Contains(x.StudentId)); if (studentId.HasValue) q = q.Where(x => x.StudentId == studentId); return Ok(await Page(q.OrderByDescending(x => x.AwardedOn), page, pageSize, ct)); }
    [HttpPost("api/v1/awards"), Authorize(Roles = "SuperAdmin,Admin,Manager,Teacher")]
    public async Task<ActionResult<Award>> CreateAward(Award value, CancellationToken ct) { if (!await Scope(db.StudentsSet).AnyAsync(x => x.Id == value.StudentId, ct)) throw new NotFoundException("Student not found."); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.AwardsSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/payments"), Authorize(Roles = "SuperAdmin,Admin,Director,Manager")]
    public async Task<ActionResult<PageResult<Payment>>> Payments(int page = 1, int pageSize = 20, Guid? studentId = null, CancellationToken ct = default)
    { var q = Scope(db.PaymentsSet.AsNoTracking()); if (studentId.HasValue) q = q.Where(x => x.StudentId == studentId); return Ok(await Page(q.OrderByDescending(x => x.OccurredAt), page, pageSize, ct)); }
    [HttpPost("api/v1/payments"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Payment>> CreatePayment(Payment value, CancellationToken ct) { EnsureBranch(value.BranchId); if (value.Amount <= 0) throw new ConflictException("Amount must be positive."); value.Id = Guid.NewGuid(); value.Currency = "TJS"; value.CreatedBy = user.UserId; db.PaymentsSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/notifications")]
    public async Task<ActionResult<PageResult<Notification>>> Notifications(int page = 1, int pageSize = 20, CancellationToken ct = default)
    { var q = db.NotificationsSet.AsNoTracking().Where(x => x.UserId == user.UserId); return Ok(await Page(q.OrderByDescending(x => x.CreatedAt), page, pageSize, ct)); }
    [HttpPost("api/v1/notifications"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Notification>> CreateNotification(Notification value, CancellationToken ct) { value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.NotificationsSet.Add(value); db.NotificationDeliveries.Add(new NotificationDelivery { NotificationId = value.Id, Channel = Domain.Enums.NotificationChannel.InApp }); await db.SaveChangesAsync(ct); return Ok(value); }

    private IQueryable<T> Scope<T>(IQueryable<T> query) where T : BranchEntity => user.IsSuperAdmin ? query : user.BranchId is Guid branch ? query.Where(x => x.BranchId == branch) : query.Where(_ => false);
    private void EnsureBranch(Guid branch) { if (!user.IsSuperAdmin && user.BranchId != branch) throw new ForbiddenException("Branch access denied."); }
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> query, int page, int pageSize, CancellationToken ct)
    { page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100); var count = await query.CountAsync(ct); var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct); return new PageResult<T>(items, page, pageSize, count); }
}
