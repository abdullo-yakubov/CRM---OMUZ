using Application.Abstractions;
using Application.Common;
using Domain.Enums;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Api.Controllers;

[ApiController, Authorize]
public sealed class DashboardController(OmuzDbContext db, ICurrentUser user) : ControllerBase
{
    [HttpGet("api/v1/portal/dashboard")]
    public async Task<ActionResult> PortalDashboard(CancellationToken ct = default)
    {
        if (user.UserId is not Guid userId) throw new ForbiddenException("Authenticated user required.");
        var student = await db.StudentsSet.AsNoTracking().SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (student is null) return Ok(await OrganizationPortalDashboard(ct));

        var branch = await db.BranchesSet.AsNoTracking().SingleAsync(x => x.Id == student.BranchId, ct);
        var timeZone = TryTimeZone(branch.TimeZone);
        var localNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);
        var today = DateOnly.FromDateTime(localNow.DateTime);
        var day = localNow.DayOfWeek;
        var activeEnrollments = db.EnrollmentsSet.AsNoTracking().Where(x => x.StudentId == student.Id && x.Status == EnrollmentStatus.Active);
        var courseIds = activeEnrollments.Select(x => x.CourseId);
        var groupIds = activeEnrollments.Select(x => x.GroupId);

        var activeCourses = await db.CoursesSet.AsNoTracking().Where(x => courseIds.Contains(x.Id) && x.Status == CourseStatus.Active).Select(x => x.Id).Distinct().CountAsync(ct);
        var averageGpa = await db.GradesSet.AsNoTracking().Where(x => x.StudentId == student.Id && x.GpaPoints.HasValue).AverageAsync(x => (decimal?)x.GpaPoints, ct) ?? 0m;
        var attendanceTotal = await db.AttendancesSet.AsNoTracking().CountAsync(x => x.StudentId == student.Id, ct);
        var attendancePresent = await db.AttendancesSet.AsNoTracking().CountAsync(x => x.StudentId == student.Id && (x.Status == AttendanceStatus.Present || x.Status == AttendanceStatus.Late), ct);
        var attendancePercent = attendanceTotal == 0 ? 0m : Math.Round(attendancePresent * 100m / attendanceTotal, 1);
        var achievements = await db.AwardsSet.AsNoTracking().CountAsync(x => x.StudentId == student.Id, ct);

        var todaySchedule = await (from schedule in db.SchedulesSet.AsNoTracking()
            join groupItem in db.GroupsSet.AsNoTracking() on schedule.GroupId equals groupItem.Id
            join course in db.CoursesSet.AsNoTracking() on schedule.CourseId equals course.Id
            join room in db.Rooms.AsNoTracking() on schedule.RoomId equals room.Id
            where groupIds.Contains(schedule.GroupId) && schedule.DayOfWeek == day && schedule.EffectiveFrom <= today && (!schedule.EffectiveTo.HasValue || schedule.EffectiveTo >= today)
            orderby schedule.StartTime
            select new { schedule.Id, schedule.StartTime, schedule.EndTime, CourseName = course.Name, GroupName = groupItem.Name, RoomName = room.Name }).ToListAsync(ct);

        var enrolledCourses = await db.CoursesSet.AsNoTracking().Where(x => courseIds.Contains(x.Id)).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(ct);
        var progress = new List<object>();
        foreach (var course in enrolledCourses)
        {
            var scores = await (from grade in db.GradesSet.AsNoTracking()
                join assessment in db.Assessments.AsNoTracking() on grade.AssessmentId equals assessment.Id
                where grade.StudentId == student.Id && assessment.CourseId == course.Id && assessment.MaxScore > 0
                select grade.Score / assessment.MaxScore * 100m).ToListAsync(ct);
            progress.Add(new { course.Id, course.Name, Percent = scores.Count == 0 ? 0m : Math.Round(scores.Average(), 1) });
        }

        return Ok(new { activeCourses, averageGpa = Math.Round(averageGpa, 2), attendancePercent, achievements, todaySchedule, courseProgress = progress });
    }

    private async Task<object> OrganizationPortalDashboard(CancellationToken ct)
    {
        var branchIds = user.IsSuperAdmin
            ? db.BranchesSet.AsNoTracking().Select(x => x.Id)
            : user.BranchId is Guid branchId ? db.BranchesSet.AsNoTracking().Where(x => x.Id == branchId).Select(x => x.Id) : db.BranchesSet.AsNoTracking().Where(_ => false).Select(x => x.Id);
        var studentIds = db.StudentsSet.AsNoTracking().Where(x => branchIds.Contains(x.BranchId)).Select(x => x.Id);
        var activeCourses = await db.CoursesSet.AsNoTracking().CountAsync(x => branchIds.Contains(x.BranchId) && x.Status == CourseStatus.Active, ct);
        var averageGpa = await db.GradesSet.AsNoTracking().Where(x => studentIds.Contains(x.StudentId) && x.GpaPoints.HasValue).AverageAsync(x => (decimal?)x.GpaPoints, ct) ?? 0m;
        var attendanceTotal = await db.AttendancesSet.AsNoTracking().CountAsync(x => studentIds.Contains(x.StudentId), ct);
        var attendancePresent = await db.AttendancesSet.AsNoTracking().CountAsync(x => studentIds.Contains(x.StudentId) && (x.Status == AttendanceStatus.Present || x.Status == AttendanceStatus.Late), ct);
        var attendancePercent = attendanceTotal == 0 ? 0m : Math.Round(attendancePresent * 100m / attendanceTotal, 1);
        var achievements = await db.AwardsSet.AsNoTracking().CountAsync(x => studentIds.Contains(x.StudentId), ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var day = DateTime.UtcNow.DayOfWeek;
        var todaySchedule = await (from schedule in db.SchedulesSet.AsNoTracking()
            join groupItem in db.GroupsSet.AsNoTracking() on schedule.GroupId equals groupItem.Id
            join course in db.CoursesSet.AsNoTracking() on schedule.CourseId equals course.Id
            join room in db.Rooms.AsNoTracking() on schedule.RoomId equals room.Id
            where branchIds.Contains(schedule.BranchId) && schedule.DayOfWeek == day && schedule.EffectiveFrom <= today && (!schedule.EffectiveTo.HasValue || schedule.EffectiveTo >= today)
            orderby schedule.StartTime
            select new { schedule.Id, schedule.StartTime, schedule.EndTime, CourseName = course.Name, GroupName = groupItem.Name, RoomName = room.Name }).Take(20).ToListAsync(ct);
        var courses = await db.CoursesSet.AsNoTracking().Where(x => branchIds.Contains(x.BranchId) && x.Status == CourseStatus.Active).OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).Take(20).ToListAsync(ct);
        var progress = new List<object>();
        foreach (var course in courses)
        {
            var scores = await (from grade in db.GradesSet.AsNoTracking()
                join assessment in db.Assessments.AsNoTracking() on grade.AssessmentId equals assessment.Id
                where studentIds.Contains(grade.StudentId) && assessment.CourseId == course.Id && assessment.MaxScore > 0
                select grade.Score / assessment.MaxScore * 100m).ToListAsync(ct);
            progress.Add(new { course.Id, course.Name, Percent = scores.Count == 0 ? 0m : Math.Round(scores.Average(), 1) });
        }
        return new { activeCourses, averageGpa = Math.Round(averageGpa, 2), attendancePercent, achievements, todaySchedule, courseProgress = progress };
    }

    [HttpGet("api/v1/dashboard")]
    public async Task<ActionResult> Get(DateOnly? from = null, DateOnly? to = null, Guid? branchId = null, CancellationToken ct = default)
    {
        var branches = Allowed(branchId); var students = db.StudentsSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)); var groups = db.GroupsSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)); var courses = db.CoursesSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)); var payments = db.PaymentsSet.AsNoTracking().Where(x => branches.Contains(x.BranchId) && x.Status == PaymentStatus.Posted);
        var start = from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); var end = to?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc); if (start.HasValue) payments = payments.Where(x => x.OccurredAt >= start); if (end.HasValue) payments = payments.Where(x => x.OccurredAt < end);
        var income = await payments.Where(x => x.Type == PaymentType.Receipt).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
        var refunds = await payments.Where(x => x.Type == PaymentType.Refund).SumAsync(x => (decimal?)x.Amount, ct) ?? 0;
        var year = DateTime.UtcNow.Year;
        var enrollmentMonths = await (from enrollment in db.EnrollmentsSet.AsNoTracking() join student in students on enrollment.StudentId equals student.Id where enrollment.EnrolledOn.Year == year select enrollment.EnrolledOn.Month).ToListAsync(ct);
        var enrollmentTrends = Enumerable.Range(1, 12).Select(month => enrollmentMonths.Count(x => x == month)).ToArray();
        var loadRows = await groups.OrderBy(x => x.Name).Take(10).Select(groupItem => new { groupItem.Name, groupItem.Capacity, ActiveStudents = db.EnrollmentsSet.Count(x => x.GroupId == groupItem.Id && x.Status == EnrollmentStatus.Active) }).ToListAsync(ct);
        var groupLoads = loadRows.Select(x => new { x.Name, x.Capacity, x.ActiveStudents, Percent = x.Capacity <= 0 ? 0 : Math.Min(100, (int)Math.Round(x.ActiveStudents * 100m / x.Capacity)) }).ToArray();
        var studentGrowth = await Growth(students.Select(x => x.CreatedAt), start, end, ct);
        var activeStudentGrowth = await Growth(students.Where(x => x.Status == StudentStatus.Active).Select(x => x.CreatedAt), start, end, ct);
        var courseGrowth = await Growth(courses.Select(x => x.CreatedAt), start, end, ct);
        var groupGrowth = await Growth(groups.Select(x => x.CreatedAt), start, end, ct);
        var financeNetPercent = income <= 0 ? 0 : Math.Clamp((int)Math.Round((income - refunds) * 100m / income), 0, 100);
        return Ok(new { totalStudents = await students.CountAsync(ct), activeStudents = await students.CountAsync(x => x.Status == StudentStatus.Active, ct), finishedStudents = await students.CountAsync(x => x.Status == StudentStatus.Finished, ct), courses = await courses.CountAsync(ct), groups = await groups.CountAsync(ct), income, refunds, year, enrollmentTrends, groupLoads, studentGrowth, activeStudentGrowth, courseGrowth, groupGrowth, financeNetPercent });
    }

    [HttpGet("api/v1/reports/{reportType}"), Authorize(Roles = "SuperAdmin,Admin,Director,Manager")]
    public async Task<ActionResult> Report(string reportType, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        var branches = Allowed(null); page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 200);
        object result = reportType.ToLowerInvariant() switch
        {
            "students" => await db.StudentsSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "teachers" => await (from t in db.TeachersSet.AsNoTracking() join e in db.EmployeesSet.AsNoTracking() on t.EmployeeId equals e.Id where branches.Contains(e.BranchId) select new { t, e.FirstName, e.LastName, e.BranchId }).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "employees" => await db.EmployeesSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "attendance" => await (from a in db.AttendancesSet.AsNoTracking() join s in db.StudentsSet.AsNoTracking() on a.StudentId equals s.Id where branches.Contains(s.BranchId) select a).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "courses" => await db.CoursesSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "finances" or "finance" => await db.PaymentsSet.AsNoTracking().Where(x => branches.Contains(x.BranchId)).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "awards" => await (from a in db.AwardsSet.AsNoTracking() join s in db.StudentsSet.AsNoTracking() on a.StudentId equals s.Id where branches.Contains(s.BranchId) select a).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            "academic" or "grades" => await (from g in db.GradesSet.AsNoTracking() join s in db.StudentsSet.AsNoTracking() on g.StudentId equals s.Id where branches.Contains(s.BranchId) select g).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct),
            _ => throw new NotFoundException("Unknown report type.")
        }; return Ok(new { items = result, page, pageSize });
    }

    [HttpPost("api/v1/exports"), Authorize(Roles = "SuperAdmin,Admin,Director,Manager")]
    public async Task<ActionResult> Export([FromBody] ExportRequest request, CancellationToken ct) { var allowed = new[] { "students", "teachers", "employees", "attendance", "courses", "finances", "awards", "academic" }; if (!allowed.Contains(request.ReportType.ToLowerInvariant())) throw new NotFoundException("Unknown report type."); var job = new Domain.Entities.BackgroundJobRecord { Type = $"Export:{request.ReportType}", Status = "Queued", CreatedBy = user.UserId }; db.BackgroundJobs.Add(job); await db.SaveChangesAsync(ct); return Accepted(new { jobId = job.Id, job.Status }); }

    private IQueryable<Guid> Allowed(Guid? requested) { if (user.IsSuperAdmin) return requested.HasValue ? db.BranchesSet.Where(x => x.Id == requested).Select(x => x.Id) : db.BranchesSet.Select(x => x.Id); var branch = user.BranchId ?? Guid.Empty; if (requested.HasValue && requested != branch) throw new ForbiddenException("Branch access denied."); return db.BranchesSet.Where(x => x.Id == branch).Select(x => x.Id); }
    private static async Task<decimal> Growth(IQueryable<DateTimeOffset> dates, DateTime? start, DateTime? end, CancellationToken ct)
    {
        if (!start.HasValue || !end.HasValue || end.Value <= start.Value) return 0;
        var startOffset = new DateTimeOffset(start.Value, TimeSpan.Zero); var endOffset = new DateTimeOffset(end.Value, TimeSpan.Zero); var previousStart = startOffset - (endOffset - startOffset);
        var current = await dates.CountAsync(x => x >= startOffset && x < endOffset, ct); var previous = await dates.CountAsync(x => x >= previousStart && x < startOffset, ct);
        return previous == 0 ? (current == 0 ? 0 : 100) : Math.Round((current - previous) * 100m / previous, 1);
    }
    private static TimeZoneInfo TryTimeZone(string id) { try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch (TimeZoneNotFoundException) { return TimeZoneInfo.Utc; } catch (InvalidTimeZoneException) { return TimeZoneInfo.Utc; } }
    public sealed record ExportRequest(string ReportType, string Format = "xlsx");
}
