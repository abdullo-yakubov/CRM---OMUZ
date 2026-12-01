namespace Domain.Entities;

public sealed class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }
    public string? Role { get; set; }
    public required string Action { get; set; }
    public required string EntityType { get; set; }
    public string? EntityId { get; set; }
    public string? OldValuesJson { get; set; }
    public string? NewValuesJson { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public bool Succeeded { get; set; }
}

public sealed class RefreshTokenRecord : BaseEntity
{
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public Guid FamilyId { get; set; }
    public Guid SessionId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? ReplacedByHash { get; set; }
    public bool IsUsed { get; set; }
}

public sealed class LoginHistory : BaseEntity
{
    public Guid? UserId { get; set; }
    public string? UserName { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public bool Succeeded { get; set; }
}

public sealed class UserBranch : BaseEntity { public Guid UserId { get; set; } public Guid BranchId { get; set; } }
public sealed class Permission : BaseEntity { public required string Name { get; set; } public string? Description { get; set; } }
public sealed class RolePermission : BaseEntity { public required string RoleId { get; set; } public Guid PermissionId { get; set; } }

public sealed class OutboxMessage : BaseEntity
{
    public required string Type { get; set; }
    public required string PayloadJson { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? Error { get; set; }
}

public sealed class BackgroundJobRecord : BaseEntity
{
    public required string Type { get; set; }
    public required string Status { get; set; }
    public int Progress { get; set; }
    public string? ResultPath { get; set; }
    public string? Error { get; set; }
}

public sealed class FileRecord : BaseEntity
{
    public required string OriginalName { get; set; }
    public required string StoredName { get; set; }
    public required string ContentType { get; set; }
    public long Size { get; set; }
    public required string Path { get; set; }
    public string? Sha256 { get; set; }
    public bool IsVirusScanned { get; set; }
}
