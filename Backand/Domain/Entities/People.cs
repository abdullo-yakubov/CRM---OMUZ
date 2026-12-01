using Domain.Enums;

namespace Domain.Entities;

public sealed class Student : BranchEntity
{
    public Guid? UserId { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? MiddleName { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? PassportNumber { get; set; }
    public string? Address { get; set; }
    public string? PhotoPath { get; set; }
    public StudentStatus Status { get; set; } = StudentStatus.Enrolled;
    public ICollection<StudentStatusHistory> StatusHistory { get; set; } = [];

    public void ChangeStatus(StudentStatus next, string reason, Guid actorId)
    {
        var allowed = Status switch
        {
            StudentStatus.Enrolled => next is StudentStatus.Active,
            StudentStatus.Active => next is StudentStatus.Finished or StudentStatus.Transferred or StudentStatus.Left or StudentStatus.Suspended or StudentStatus.Expelled,
            StudentStatus.Suspended => next is StudentStatus.Active or StudentStatus.Left or StudentStatus.Expelled,
            StudentStatus.Transferred => next is StudentStatus.Active,
            _ => false
        };
        if (!allowed) throw new InvalidOperationException($"Status transition {Status} -> {next} is not allowed.");
        StatusHistory.Add(new StudentStatusHistory { StudentId = Id, OldStatus = Status, NewStatus = next, Reason = reason, ChangedBy = actorId });
        Status = next;
    }
}

public sealed class StudentStatusHistory : BaseEntity
{
    public Guid StudentId { get; set; }
    public StudentStatus OldStatus { get; set; }
    public StudentStatus NewStatus { get; set; }
    public required string Reason { get; set; }
    public string? Comment { get; set; }
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ChangedBy { get; set; }
}

public sealed class StudentDocument : BaseEntity
{
    public Guid StudentId { get; set; }
    public required string Type { get; set; }
    public string? Number { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public required Guid FileRecordId { get; set; }
}

public sealed class ParentStudent : BaseEntity
{
    public Guid ParentUserId { get; set; }
    public Guid StudentId { get; set; }
    public string Relationship { get; set; } = "Parent";
}

public sealed class Employee : BranchEntity
{
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public required string Position { get; set; }
    public Guid? DepartmentId { get; set; }
    public decimal Salary { get; set; }
    public DateOnly HireDate { get; set; }
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
}

public sealed class Teacher : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public string? Specialization { get; set; }
    public int ExperienceYears { get; set; }
    public string? Education { get; set; }
}

public sealed class EmployeeHistory : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public required string Field { get; set; }
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Reason { get; set; }
}

public sealed class EmployeeAttendance : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly? CheckIn { get; set; }
    public TimeOnly? CheckOut { get; set; }
}

public sealed class Payroll : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public DateOnly Period { get; set; }
    public decimal BaseSalary { get; set; }
    public decimal Adjustments { get; set; }
    public decimal NetAmount { get; set; }
}
