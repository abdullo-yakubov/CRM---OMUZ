using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.Property(x => x.FirstName).HasMaxLength(100).IsRequired(); b.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        b.Property(x => x.Email).HasMaxLength(256); b.Property(x => x.Phone).HasMaxLength(30); b.Property(x => x.PassportNumber).HasMaxLength(50);
        b.HasIndex(x => x.UserId).IsUnique().HasFilter("\"UserId\" IS NOT NULL AND \"IsDeleted\" = false");
        b.HasIndex(x => x.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL AND \"IsDeleted\" = false");
        b.HasIndex(x => x.PassportNumber).IsUnique().HasFilter("\"PassportNumber\" IS NOT NULL AND \"IsDeleted\" = false");
        b.HasIndex(x => new { x.BranchId, x.Status }); b.HasQueryFilter(x => !x.IsDeleted);
        b.Ignore(x => x.StatusHistory);
    }
}

public sealed class BranchConfiguration : IEntityTypeConfiguration<Branch>
{
    public void Configure(EntityTypeBuilder<Branch> b) { b.Property(x => x.Name).HasMaxLength(200).IsRequired(); b.Property(x => x.Code).HasMaxLength(30).IsRequired(); b.HasIndex(x => x.Code).IsUnique(); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class GroupConfiguration : IEntityTypeConfiguration<Group>
{
    public void Configure(EntityTypeBuilder<Group> b) { b.ToTable(t => { t.HasCheckConstraint("CK_Group_Capacity", "\"Capacity\" > 0"); t.HasCheckConstraint("CK_Group_Dates", "\"EndDate\" >= \"StartDate\""); }); b.HasIndex(x => new { x.BranchId, x.CourseId }); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> b) { b.Property(x => x.Price).HasPrecision(18, 2); b.ToTable(t => t.HasCheckConstraint("CK_Course_Price", "\"Price\" >= 0")); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class ScheduleConfiguration : IEntityTypeConfiguration<Schedule>
{
    public void Configure(EntityTypeBuilder<Schedule> b) { b.ToTable(t => t.HasCheckConstraint("CK_Schedule_Time", "\"EndTime\" > \"StartTime\"")); b.HasIndex(x => new { x.TeacherId, x.DayOfWeek, x.StartTime, x.EndTime }); b.HasIndex(x => new { x.GroupId, x.DayOfWeek }); b.HasIndex(x => new { x.RoomId, x.DayOfWeek }); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b) { b.HasIndex(x => new { x.StudentId, x.GroupId }).IsUnique().HasFilter($"\"Status\" = {(int)EnrollmentStatus.Active} AND \"IsDeleted\" = false"); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b) { b.Property(x => x.Amount).HasPrecision(18, 2); b.HasIndex(x => new { x.BranchId, x.OccurredAt }); b.HasQueryFilter(x => !x.IsDeleted); }
}

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> b) { b.Property(x => x.Name).HasMaxLength(150).IsRequired(); b.HasIndex(x => x.Name).IsUnique(); }
}

public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshTokenRecord>
{
    public void Configure(EntityTypeBuilder<RefreshTokenRecord> b) { b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired(); b.HasIndex(x => x.TokenHash).IsUnique(); b.HasIndex(x => new { x.UserId, x.FamilyId }); }
}

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b) { b.HasIndex(x => x.CreatedAt); b.HasIndex(x => new { x.EntityType, x.EntityId }); }
}

public sealed class LeadConfiguration : IEntityTypeConfiguration<Lead>
{
    public void Configure(EntityTypeBuilder<Lead> b)
    {
        b.Property(x => x.FullName).HasMaxLength(200).IsRequired();
        b.Property(x => x.Phone).HasMaxLength(30); b.Property(x => x.Email).HasMaxLength(256);
        b.Property(x => x.Source).HasMaxLength(100); b.Property(x => x.LostReason).HasMaxLength(500); b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.HasIndex(x => new { x.BranchId, x.Status }); b.HasIndex(x => x.NextContactAt);
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}

public sealed class RiskSnapshotConfiguration : IEntityTypeConfiguration<RiskSnapshot>
{
    public void Configure(EntityTypeBuilder<RiskSnapshot> b)
    {
        b.Property(x => x.Level).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(x => new { x.StudentId, x.Day }).IsUnique();
        b.HasIndex(x => new { x.BranchId, x.Day });
        b.HasQueryFilter(x => !x.IsDeleted);
    }
}
