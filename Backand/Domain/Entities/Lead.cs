using Domain.Enums;

namespace Domain.Entities;

/// <summary>Sales-funnel prospect. Converted into a <see cref="Student"/> through <see cref="MarkConverted"/>.</summary>
public sealed class Lead : BranchEntity
{
    public required string FullName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Source { get; set; }
    public Guid? InterestedCourseId { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public string? LostReason { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset? NextContactAt { get; set; }
    public Guid? ConvertedStudentId { get; set; }

    public void ChangeStatus(LeadStatus next, string? lostReason = null)
    {
        if (next == LeadStatus.Won) throw new InvalidOperationException("A lead becomes Won only by conversion to a student.");
        var allowed = Status switch
        {
            LeadStatus.New => next is LeadStatus.Contacted or LeadStatus.Lost,
            LeadStatus.Contacted => next is LeadStatus.TrialScheduled or LeadStatus.Lost,
            LeadStatus.TrialScheduled => next is LeadStatus.Contacted or LeadStatus.Lost,
            _ => false
        };
        if (!allowed) throw new InvalidOperationException($"Lead transition {Status} -> {next} is not allowed.");
        if (next == LeadStatus.Lost && string.IsNullOrWhiteSpace(lostReason)) throw new InvalidOperationException("A reason is required to mark a lead as lost.");
        Status = next;
        LostReason = next == LeadStatus.Lost ? lostReason!.Trim() : null;
    }

    public void MarkConverted(Guid studentId)
    {
        if (Status is not (LeadStatus.Contacted or LeadStatus.TrialScheduled)) throw new InvalidOperationException($"A lead in status {Status} cannot be converted.");
        Status = LeadStatus.Won;
        ConvertedStudentId = studentId;
    }
}
