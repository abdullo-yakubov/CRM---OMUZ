using Domain.Enums;

namespace Domain.Entities;

public sealed class PaymentCategory : BaseEntity { public required string Name { get; set; } public PaymentType Type { get; set; } }

public sealed class Payment : BranchEntity
{
    public Guid StudentId { get; set; }
    public Guid CategoryId { get; set; }
    public Guid? CourseId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "TJS";
    public string? Method { get; set; }
    public string? TransactionNumber { get; set; }
    public PaymentType Type { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Draft;
    public Guid? ReversesPaymentId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public required string Title { get; set; }
    public required string Body { get; set; }
    public DateTimeOffset? ScheduledAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed class NotificationTemplate : BaseEntity
{
    public required string Code { get; set; }
    public required string Locale { get; set; }
    public required string Subject { get; set; }
    public required string Body { get; set; }
}

public sealed class NotificationDelivery : BaseEntity
{
    public Guid NotificationId { get; set; }
    public NotificationChannel Channel { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Queued;
    public int Attempts { get; set; }
    public string? LastError { get; set; }
}

public sealed class UserPreference : BaseEntity
{
    public Guid UserId { get; set; }
    public NotificationChannel Channel { get; set; }
    public bool Enabled { get; set; } = true;
    public string Locale { get; set; } = "ru";
}
