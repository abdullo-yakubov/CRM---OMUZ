using Application.Abstractions;
using Application.Features.Finance;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace Application.Features.Analytics;

public static class RiskCalculator
{
    /// <summary>Assesses every student in <paramref name="active"/> (callers decide scope and status filtering).</summary>
    public static List<AtRiskStudentDto> Assess(IAppDbContext db, IQueryable<Student> active)
    {
        var ids = active.Select(s => s.Id);
        var attendance = db.Attendances.Where(a => ids.Contains(a.StudentId)).GroupBy(a => a.StudentId)
            .Select(g => new { StudentId = g.Key, Total = g.Count(), Absent = g.Count(a => a.Status == AttendanceStatus.Absent), Late = g.Count(a => a.Status == AttendanceStatus.Late) })
            .ToDictionary(x => x.StudentId);

        var grades = (from g in db.Grades join a in db.Assessments on g.AssessmentId equals a.Id
                      where ids.Contains(g.StudentId) && a.MaxScore > 0
                      group new { g.Score, a.MaxScore } by g.StudentId into grp
                      select new { StudentId = grp.Key, Percent = grp.Average(x => x.Score / x.MaxScore * 100m) })
            .ToDictionary(x => x.StudentId, x => x.Percent);

        var debts = StudentBalances.DebtByStudent(db, active);
        return active.Select(s => new { s.Id, s.FirstName, s.LastName, s.BranchId }).ToList()
            .Select(s =>
            {
                attendance.TryGetValue(s.Id, out var att);
                var debt = debts.GetValueOrDefault(s.Id);
                var risk = StudentRisk.Assess(new RiskInput(att?.Total ?? 0, att?.Absent ?? 0, att?.Late ?? 0, grades.TryGetValue(s.Id, out var p) ? p : null, debt));
                return new AtRiskStudentDto(s.Id, $"{s.LastName} {s.FirstName}", s.BranchId, risk.Score, risk.Level, risk.Factors, debt);
            }).ToList();
    }
}
