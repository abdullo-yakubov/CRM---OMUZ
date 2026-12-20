using Application.Abstractions;
using Application.Features.Analytics;
using Application.Features.Finance;
using Domain.Entities;
using Domain.Enums;
using MediatR;

namespace Application.Features.Automation;

public sealed record AutomationResult(int DebtReminders, int LeadFollowUps, int RiskSnapshots = 0);
public sealed record RunAutomationCommand(DateTimeOffset? Now = null) : IRequest<AutomationResult>;

/// <summary>
/// System job (no branch scoping, runs as the platform): creates in-app notifications for
/// students with debt and for overdue lead follow-ups. Idempotent: the same (user, title)
/// is not notified again within its dedup window, so repeated runs never spam.
/// </summary>
public sealed class RunAutomationHandler(IAppDbContext db) : IRequestHandler<RunAutomationCommand, AutomationResult>
{
    public const string DebtTitle = "Payment reminder";
    public static readonly TimeSpan DebtWindow = TimeSpan.FromDays(7);
    public static readonly TimeSpan LeadWindow = TimeSpan.FromHours(24);

    public async Task<AutomationResult> Handle(RunAutomationCommand c, CancellationToken ct)
    {
        var now = c.Now ?? DateTimeOffset.UtcNow;
        var debts = NotifyDebtors(now);
        var leads = NotifyOverdueLeads(now);
        var snapshots = RecordRiskSnapshots(now);
        if (debts + leads + snapshots > 0) await db.SaveChangesAsync(ct);
        return new AutomationResult(debts, leads, snapshots);
    }

    /// <summary>Stores one risk reading per active student per UTC day (existing rows are kept, so reruns are no-ops).</summary>
    private int RecordRiskSnapshots(DateTimeOffset now)
    {
        var day = DateOnly.FromDateTime(now.UtcDateTime);
        var done = db.RiskSnapshots.Where(x => x.Day == day).Select(x => x.StudentId).ToList().ToHashSet();
        var count = 0;
        foreach (var r in RiskCalculator.Assess(db, db.Students.Where(s => s.Status == StudentStatus.Active)))
        {
            if (!done.Add(r.StudentId)) continue;
            db.Add(new RiskSnapshot { StudentId = r.StudentId, BranchId = r.BranchId, Day = day, Score = r.Score, Level = r.Level });
            count++;
        }
        return count;
    }

    private int NotifyDebtors(DateTimeOffset now)
    {
        var students = db.Students.Where(s => s.Status == StudentStatus.Active && s.UserId != null);
        var owing = StudentBalances.DebtByStudent(db, students).Where(x => x.Value > 0).ToDictionary(x => x.Key, x => x.Value);
        if (owing.Count == 0) return 0;
        var since = now - DebtWindow;
        var already = db.Notifications.Where(n => n.Title == DebtTitle && n.CreatedAt >= since).Select(n => n.UserId).ToList().ToHashSet();
        var count = 0;
        foreach (var s in students.Select(s => new { s.Id, s.UserId }).ToList().Where(s => owing.ContainsKey(s.Id)))
        {
            if (!already.Add(s.UserId!.Value)) continue;
            db.Add(new Notification { UserId = s.UserId.Value, Title = DebtTitle, Body = $"You have an outstanding balance of {owing[s.Id]:0.##}. Please contact your branch to settle it." });
            count++;
        }
        return count;
    }

    private int NotifyOverdueLeads(DateTimeOffset now)
    {
        var overdue = db.Leads.Where(l => l.AssignedToUserId != null && l.NextContactAt != null && l.NextContactAt <= now && (l.Status == LeadStatus.New || l.Status == LeadStatus.Contacted || l.Status == LeadStatus.TrialScheduled))
            .Select(l => new { l.Id, l.FullName, l.AssignedToUserId }).ToList();
        if (overdue.Count == 0) return 0;
        var since = now - LeadWindow;
        var already = db.Notifications.Where(n => n.CreatedAt >= since && n.Title.StartsWith("Lead follow-up")).Select(n => new { n.UserId, n.Title }).ToList().Select(n => (n.UserId, n.Title)).ToHashSet();
        var count = 0;
        foreach (var l in overdue)
        {
            var title = $"Lead follow-up: {l.FullName}";
            if (!already.Add((l.AssignedToUserId!.Value, title))) continue;
            db.Add(new Notification { UserId = l.AssignedToUserId.Value, Title = title, Body = "The scheduled contact date for this lead has passed." });
            count++;
        }
        return count;
    }
}
