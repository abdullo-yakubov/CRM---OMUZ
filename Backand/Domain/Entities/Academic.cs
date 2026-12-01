using Domain.Enums;

namespace Domain.Entities;

public sealed class Course : BranchEntity
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public int DurationHours { get; set; }
    public decimal Price { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public CourseStatus Status { get; set; } = CourseStatus.Draft;
}

public sealed class CourseTeacher : BaseEntity { public Guid CourseId { get; set; } public Guid TeacherId { get; set; } }

public sealed class Group : BranchEntity
{
    public required string Name { get; set; }
    public Guid CourseId { get; set; }
    public Guid? TeacherId { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int Capacity { get; set; }
    public string? Description { get; set; }
}

public sealed class Enrollment : BaseEntity
{
    public Guid StudentId { get; set; }
    public Guid CourseId { get; set; }
    public Guid GroupId { get; set; }
    public DateOnly EnrolledOn { get; set; }
    public EnrollmentStatus Status { get; set; } = EnrollmentStatus.Active;
    public DateOnly? CompletedOn { get; set; }
}

public sealed class StudentTransfer : BaseEntity
{
    public Guid StudentId { get; set; }
    public Guid FromGroupId { get; set; }
    public Guid ToGroupId { get; set; }
    public DateOnly TransferDate { get; set; }
    public required string Reason { get; set; }
}

public sealed class Attendance : BaseEntity
{
    public Guid LessonId { get; set; }
    public Guid StudentId { get; set; }
    public AttendanceStatus Status { get; set; }
    public string? Comment { get; set; }
    public Guid? EvidenceFileId { get; set; }
}

public sealed class Assessment : BaseEntity
{
    public Guid CourseId { get; set; }
    public required string Name { get; set; }
    public decimal MaxScore { get; set; } = 100;
    public decimal Weight { get; set; } = 1;
    public bool IsClosed { get; set; }
}

public sealed class Grade : BaseEntity
{
    public Guid AssessmentId { get; set; }
    public Guid StudentId { get; set; }
    public decimal Score { get; set; }
    public string? LetterGrade { get; set; }
    public decimal? GpaPoints { get; set; }
    public string? ChangeReason { get; set; }
}

public sealed class GradingScale : BaseEntity
{
    public required string Name { get; set; }
    public decimal MinPercent { get; set; }
    public decimal MaxPercent { get; set; }
    public required string Letter { get; set; }
    public decimal GpaPoints { get; set; }
}

public sealed class Award : BaseEntity
{
    public Guid StudentId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public required string Type { get; set; }
    public DateOnly AwardedOn { get; set; }
    public Guid? CertificateFileId { get; set; }
}
