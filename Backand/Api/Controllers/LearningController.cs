using Application.Abstractions;
using Application.Common;
using Application.Dto;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Authorize]
public sealed class LearningController(OmuzDbContext db, ICurrentUser user) : ControllerBase
{
    [HttpGet("api/v1/schedules")]
    public async Task<ActionResult<PageResult<Schedule>>> Schedules(int page = 1, int pageSize = 50, Guid? groupId = null, CancellationToken ct = default)
    { var q = Scope(db.SchedulesSet.AsNoTracking()); if (groupId.HasValue) q = q.Where(x => x.GroupId == groupId); return Ok(await Page(q.OrderBy(x => x.DayOfWeek).ThenBy(x => x.StartTime), page, pageSize, ct)); }

    [HttpPost("api/v1/schedules"), Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<Schedule>> CreateSchedule(ScheduleRequest request, CancellationToken ct)
    {
        EnsureBranch(request.BranchId); if (request.EndTime <= request.StartTime) throw new ConflictException("End time must be after start time.");
        var conflict = await Scope(db.SchedulesSet).AnyAsync(x => x.DayOfWeek == request.DayOfWeek && x.StartTime < request.EndTime && request.StartTime < x.EndTime && (x.TeacherId == request.TeacherId || x.GroupId == request.GroupId || x.RoomId == request.RoomId) && (!x.EffectiveTo.HasValue || x.EffectiveTo >= request.EffectiveFrom) && (!request.EffectiveTo.HasValue || request.EffectiveTo >= x.EffectiveFrom), ct);
        if (conflict) throw new ConflictException("Schedule conflicts with a teacher, group, or room booking.");
        var value = new Schedule { GroupId = request.GroupId, CourseId = request.CourseId, TeacherId = request.TeacherId, RoomId = request.RoomId, BranchId = request.BranchId, DayOfWeek = request.DayOfWeek, StartTime = request.StartTime, EndTime = request.EndTime, EffectiveFrom = request.EffectiveFrom, EffectiveTo = request.EffectiveTo, CreatedBy = user.UserId };
        db.SchedulesSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value);
    }

    [HttpGet("api/v1/attendance")]
    public async Task<ActionResult<PageResult<Attendance>>> Attendance(int page = 1, int pageSize = 100, Guid? lessonId = null, Guid? studentId = null, CancellationToken ct = default)
    { var allowed = Scope(db.StudentsSet).Select(x => x.Id); var q = db.AttendancesSet.AsNoTracking().Where(x => allowed.Contains(x.StudentId)); if (lessonId.HasValue) q = q.Where(x => x.LessonId == lessonId); if (studentId.HasValue) q = q.Where(x => x.StudentId == studentId); return Ok(await Page(q.OrderBy(x => x.StudentId), page, pageSize, ct)); }

    [HttpPost("api/v1/attendance"), Authorize(Roles = "SuperAdmin,Admin,Manager,Teacher")]
    public async Task<ActionResult<Attendance>> CreateAttendance(Attendance value, CancellationToken ct) { await EnsureStudent(value.StudentId, ct); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.AttendancesSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }
    [HttpPut("api/v1/attendance/{id:guid}"), Authorize(Roles = "SuperAdmin,Admin,Manager,Teacher")]
    public async Task<ActionResult<Attendance>> UpdateAttendance(Guid id, Attendance input, CancellationToken ct) { var value = await db.AttendancesSet.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Attendance not found."); await EnsureStudent(value.StudentId, ct); value.Status = input.Status; value.Comment = input.Comment; value.EvidenceFileId = input.EvidenceFileId; value.UpdatedBy = user.UserId; await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpGet("api/v1/grades")]
    public async Task<ActionResult<PageResult<Grade>>> Grades(int page = 1, int pageSize = 100, Guid? studentId = null, CancellationToken ct = default)
    { var allowed = Scope(db.StudentsSet).Select(x => x.Id); var q = db.GradesSet.AsNoTracking().Where(x => allowed.Contains(x.StudentId)); if (studentId.HasValue) q = q.Where(x => x.StudentId == studentId); return Ok(await Page(q.OrderBy(x => x.StudentId), page, pageSize, ct)); }

    [HttpPost("api/v1/grades"), Authorize(Roles = "SuperAdmin,Admin,Manager,Teacher")]
    public async Task<ActionResult<Grade>> CreateGrade(Grade value, CancellationToken ct)
    { await EnsureStudent(value.StudentId, ct); var assessment = await db.Assessments.FindAsync([value.AssessmentId], ct) ?? throw new NotFoundException("Assessment not found."); if (value.Score < 0 || value.Score > assessment.MaxScore) throw new ConflictException("Score is outside assessment range."); await ApplyScale(value, assessment, ct); value.Id = Guid.NewGuid(); value.CreatedBy = user.UserId; db.GradesSet.Add(value); await db.SaveChangesAsync(ct); return Ok(value); }

    [HttpPut("api/v1/grades/{id:guid}"), Authorize(Roles = "SuperAdmin,Admin,Teacher")]
    public async Task<ActionResult<Grade>> UpdateGrade(Guid id, Grade input, CancellationToken ct)
    { var value = await db.GradesSet.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Grade not found."); await EnsureStudent(value.StudentId, ct); var assessment = await db.Assessments.FindAsync([value.AssessmentId], ct) ?? throw new NotFoundException("Assessment not found."); if (assessment.IsClosed && !user.HasPermission("Grades.EditClosed")) throw new ForbiddenException("Assessment period is closed."); if (assessment.IsClosed && string.IsNullOrWhiteSpace(input.ChangeReason)) throw new ConflictException("Change reason is required."); value.Score = input.Score; value.ChangeReason = input.ChangeReason; value.UpdatedBy = user.UserId; await ApplyScale(value, assessment, ct); await db.SaveChangesAsync(ct); return Ok(value); }

    private async Task ApplyScale(Grade grade, Assessment assessment, CancellationToken ct) { var percent = assessment.MaxScore == 0 ? 0 : grade.Score / assessment.MaxScore * 100; var scale = await db.GradingScales.AsNoTracking().Where(x => percent >= x.MinPercent && percent <= x.MaxPercent).OrderByDescending(x => x.MinPercent).FirstOrDefaultAsync(ct); grade.LetterGrade = scale?.Letter; grade.GpaPoints = scale?.GpaPoints; }
    private IQueryable<T> Scope<T>(IQueryable<T> q) where T : BranchEntity => user.IsSuperAdmin ? q : user.BranchId is Guid b ? q.Where(x => x.BranchId == b) : q.Where(_ => false);
    private async Task EnsureStudent(Guid id, CancellationToken ct) { if (!await Scope(db.StudentsSet).AnyAsync(x => x.Id == id, ct)) throw new NotFoundException("Student not found."); }
    private void EnsureBranch(Guid id) { if (!user.IsSuperAdmin && user.BranchId != id) throw new ForbiddenException("Branch access denied."); }
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> q, int page, int size, CancellationToken ct) { page = Math.Max(1, page); size = Math.Clamp(size, 1, 200); var count = await q.CountAsync(ct); return new(await q.Skip((page - 1) * size).Take(size).ToListAsync(ct), page, size, count); }
}
