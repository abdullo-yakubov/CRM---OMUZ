namespace Domain.Entities;

public sealed class Branch : BaseEntity
{
    public required string Name { get; set; }
    public required string Code { get; set; }
    public string Address { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string TimeZone { get; set; } = "Asia/Samarkand";
    public Guid? ManagerId { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class Department : BranchEntity
{
    public required string Name { get; set; }
    public string? Description { get; set; }
}

public sealed class Room : BranchEntity
{
    public required string Name { get; set; }
    public int Capacity { get; set; }
}

public sealed class SystemSetting : BaseEntity
{
    public required string Key { get; set; }
    public required string Value { get; set; }
    public string? Description { get; set; }
}
