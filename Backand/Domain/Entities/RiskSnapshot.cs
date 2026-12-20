using Domain.Enums;

namespace Domain.Entities;

/// <summary>Daily, system-generated churn-risk reading for one student; the basis of risk trends over time. One row per (student, day).</summary>
public sealed class RiskSnapshot : BranchEntity
{
    public Guid StudentId { get; set; }
    public DateOnly Day { get; set; }
    public int Score { get; set; }
    public RiskLevel Level { get; set; }
}
