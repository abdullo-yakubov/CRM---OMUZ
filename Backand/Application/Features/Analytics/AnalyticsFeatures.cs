using Application.Abstractions;
using Application.Features.Finance;
using Domain.Enums;
using Domain.Services;
using MediatR;

namespace Application.Features.Analytics;

public sealed record AtRiskStudentDto(Guid StudentId, string FullName, Guid BranchId, int Score, RiskLevel Level, IReadOnlyList<string> Factors, decimal Debt);
public sealed record GetAtRiskStudentsQuery(RiskLevel MinLevel = RiskLevel.Medium, int Take = 50) : IRequest<IReadOnlyList<AtRiskStudentDto>>;

public sealed class GetAtRiskStudentsHandler(IAppDbContext db, ICurrentUser user) : IRequestHandler<GetAtRiskStudentsQuery, IReadOnlyList<AtRiskStudentDto>>
{
    public Task<IReadOnlyList<AtRiskStudentDto>> Handle(GetAtRiskStudentsQuery q, CancellationToken ct)
    {
        var active = StudentBalances.Scoped(db, user).Where(s => s.Status == StudentStatus.Active);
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
        var result = active.Select(s => new { s.Id, s.FirstName, s.LastName, s.BranchId }).ToList()
            .Select(s =>
            {
                attendance.TryGetValue(s.Id, out var att);
                var debt = debts.GetValueOrDefault(s.Id);
                var risk = StudentRisk.Assess(new RiskInput(att?.Total ?? 0, att?.Absent ?? 0, att?.Late ?? 0, grades.TryGetValue(s.Id, out var p) ? p : null, debt));
                return new AtRiskStudentDto(s.Id, $"{s.LastName} {s.FirstName}", s.BranchId, risk.Score, risk.Level, risk.Factors, debt);
            })
            .Where(x => x.Level >= q.MinLevel).OrderByDescending(x => x.Score).Take(Math.Clamp(q.Take, 1, 200)).ToList();
        return Task.FromResult<IReadOnlyList<AtRiskStudentDto>>(result);
    }
}
