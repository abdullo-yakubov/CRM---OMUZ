namespace Domain.Entities;

public sealed class Schedule : BranchEntity
{
    public Guid GroupId { get; set; }
    public Guid CourseId { get; set; }
    public Guid TeacherId { get; set; }
    public Guid RoomId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
}

public sealed class Lesson : BranchEntity
{
    public Guid ScheduleId { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsCancelled { get; set; }
}

public sealed class ScheduleException : BaseEntity
{
    public Guid ScheduleId { get; set; }
    public DateOnly Date { get; set; }
    public bool IsCancelled { get; set; }
    public TimeOnly? NewStartTime { get; set; }
    public TimeOnly? NewEndTime { get; set; }
    public Guid? NewRoomId { get; set; }
    public string? Reason { get; set; }
}
