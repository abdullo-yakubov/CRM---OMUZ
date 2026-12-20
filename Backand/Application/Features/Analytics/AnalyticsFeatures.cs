using Application.Abstractions;
using Application.Features.Finance;
using Domain.Enums;
using MediatR;

namespace Application.Features.Analytics;

public sealed record AtRiskStudentDto(Guid StudentId, string FullName, Guid BranchId, int Score, RiskLevel Level, IReadOnlyList<string> Factors, decimal Debt);
public sealed record GetAtRiskStudentsQuery(RiskLevel MinLevel = RiskLevel.Medium, int Take = 50) : IRequest<IReadOnlyList<AtRiskStudentDto>>;

public sealed class GetAtRiskStudentsHandler(IAppDbContext db, ICurrentUser user) : IRequestHandler<GetAtRiskStudentsQuery, IReadOnlyList<AtRiskStudentDto>>
{
    public Task<IReadOnlyList<AtRiskStudentDto>> Handle(GetAtRiskStudentsQuery q, CancellationToken ct)
    {
        var active = StudentBalances.Scoped(db, user).Where(s => s.Status == StudentStatus.Active);
        var result = RiskCalculator.Assess(db, active)
            .Where(x => x.Level >= q.MinLevel).OrderByDescending(x => x.Score).Take(Math.Clamp(q.Take, 1, 200)).ToList();
        return Task.FromResult<IReadOnlyList<AtRiskStudentDto>>(result);
    }
}

public sealed record RiskTrendPoint(DateOnly Day, int Students, double AverageScore, int HighRisk);
public sealed record GetRiskTrendQuery(int Days = 30, DateOnly? Today = null) : IRequest<IReadOnlyList<RiskTrendPoint>>;

/// <summary>Per-day aggregate of stored snapshots (branch-scoped). Days without a snapshot are simply absent.</summary>
public sealed class GetRiskTrendHandler(IAppDbContext db, ICurrentUser user) : IRequestHandler<GetRiskTrendQuery, IReadOnlyList<RiskTrendPoint>>
{
    public Task<IReadOnlyList<RiskTrendPoint>> Handle(GetRiskTrendQuery q, CancellationToken ct)
    {
        var today = q.Today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var from = today.AddDays(-(Math.Clamp(q.Days, 1, 365) - 1));
        var scoped = user.IsSuperAdmin ? db.RiskSnapshots : user.BranchId is Guid b ? db.RiskSnapshots.Where(x => x.BranchId == b) : db.RiskSnapshots.Where(_ => false);
        var rows = scoped.Where(x => x.Day >= from && x.Day <= today).Select(x => new { x.Day, x.Score, x.Level }).ToList();
        IReadOnlyList<RiskTrendPoint> result = rows.GroupBy(x => x.Day).OrderBy(g => g.Key)
            .Select(g => new RiskTrendPoint(g.Key, g.Count(), Math.Round(g.Average(x => (double)x.Score), 1), g.Count(x => x.Level == RiskLevel.High))).ToList();
        return Task.FromResult(result);
    }
}
