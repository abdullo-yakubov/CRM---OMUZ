using Application.Abstractions;
using Domain.Entities;
using Infrastructure.Auth;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Infrastructure.Persistence;

public sealed class OmuzDbContext(DbContextOptions<OmuzDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options), IAppDbContext
{
    public DbSet<Student> StudentsSet => Set<Student>();
    public DbSet<StudentStatusHistory> StudentStatusHistoriesSet => Set<StudentStatusHistory>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<ParentStudent> ParentStudents => Set<ParentStudent>();
    public DbSet<Branch> BranchesSet => Set<Branch>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Employee> EmployeesSet => Set<Employee>();
    public DbSet<Teacher> TeachersSet => Set<Teacher>();
    public DbSet<EmployeeHistory> EmployeeHistories => Set<EmployeeHistory>();
    public DbSet<EmployeeAttendance> EmployeeAttendances => Set<EmployeeAttendance>();
    public DbSet<Payroll> Payrolls => Set<Payroll>();
    public DbSet<Course> CoursesSet => Set<Course>();
    public DbSet<CourseTeacher> CourseTeachers => Set<CourseTeacher>();
    public DbSet<Group> GroupsSet => Set<Group>();
    public DbSet<Enrollment> EnrollmentsSet => Set<Enrollment>();
    public DbSet<StudentTransfer> StudentTransfersSet => Set<StudentTransfer>();
    public DbSet<Schedule> SchedulesSet => Set<Schedule>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<ScheduleException> ScheduleExceptions => Set<ScheduleException>();
    public DbSet<Attendance> AttendancesSet => Set<Attendance>();
    public DbSet<Assessment> Assessments => Set<Assessment>();
    public DbSet<Grade> GradesSet => Set<Grade>();
    public DbSet<GradingScale> GradingScales => Set<GradingScale>();
    public DbSet<Award> AwardsSet => Set<Award>();
    public DbSet<Payment> PaymentsSet => Set<Payment>();
    public DbSet<PaymentCategory> PaymentCategories => Set<PaymentCategory>();
    public DbSet<Notification> NotificationsSet => Set<Notification>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<UserPreference> UserPreferences => Set<UserPreference>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<RefreshTokenRecord> RefreshTokens => Set<RefreshTokenRecord>();
    public DbSet<LoginHistory> LoginHistories => Set<LoginHistory>();
    public DbSet<UserBranch> UserBranches => Set<UserBranch>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<BackgroundJobRecord> BackgroundJobs => Set<BackgroundJobRecord>();
    public DbSet<FileRecord> Files => Set<FileRecord>();
    public DbSet<Lead> LeadsSet => Set<Lead>();
    public DbSet<RiskSnapshot> RiskSnapshotsSet => Set<RiskSnapshot>();

    IQueryable<Student> IAppDbContext.Students => StudentsSet;
    IQueryable<StudentStatusHistory> IAppDbContext.StudentStatusHistories => StudentStatusHistoriesSet;
    IQueryable<Group> IAppDbContext.Groups => GroupsSet;
    IQueryable<Course> IAppDbContext.Courses => CoursesSet;
    IQueryable<Enrollment> IAppDbContext.Enrollments => EnrollmentsSet;
    IQueryable<StudentTransfer> IAppDbContext.StudentTransfers => StudentTransfersSet;
    IQueryable<Schedule> IAppDbContext.Schedules => SchedulesSet;
    IQueryable<Payment> IAppDbContext.Payments => PaymentsSet;
    IQueryable<Branch> IAppDbContext.Branches => BranchesSet;
    IQueryable<Employee> IAppDbContext.Employees => EmployeesSet;
    IQueryable<Teacher> IAppDbContext.Teachers => TeachersSet;
    IQueryable<Attendance> IAppDbContext.Attendances => AttendancesSet;
    IQueryable<Grade> IAppDbContext.Grades => GradesSet;
    IQueryable<Award> IAppDbContext.Awards => AwardsSet;
    IQueryable<Notification> IAppDbContext.Notifications => NotificationsSet;
    IQueryable<Assessment> IAppDbContext.Assessments => Assessments;
    IQueryable<Lead> IAppDbContext.Leads => LeadsSet;
    IQueryable<RiskSnapshot> IAppDbContext.RiskSnapshots => RiskSnapshotsSet;

    void IAppDbContext.Add<T>(T entity) => Add(entity);
    void IAppDbContext.Remove<T>(T entity) => Remove(entity);

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        if (Database.CurrentTransaction is not null) { await action(cancellationToken); return; }
        await using var transaction = await Database.BeginTransactionAsync(cancellationToken);
        await action(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(OmuzDbContext).Assembly);
        foreach (var type in builder.Model.GetEntityTypes().Where(x => typeof(BaseEntity).IsAssignableFrom(x.ClrType)))
        {
            builder.Entity(type.ClrType).Property(nameof(BaseEntity.Version)).IsConcurrencyToken();
            builder.Entity(type.ClrType).HasIndex(nameof(BaseEntity.IsDeleted));
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var changed = ChangeTracker.Entries<BaseEntity>().Where(x => x.Entity is not AuditLog && x.Entity is not RiskSnapshot && x.Entity is not RefreshTokenRecord && x.Entity is not LoginHistory && x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted).ToList();
        foreach (var entry in changed.Where(x => x.State == EntityState.Modified))
        {
            entry.Entity.UpdatedAt ??= DateTimeOffset.UtcNow;
            entry.Entity.Version++;
        }
        foreach (var entry in changed)
        {
            var oldValues = entry.State == EntityState.Added ? null : entry.Properties.Where(x => x.IsModified || entry.State == EntityState.Deleted).ToDictionary(x => x.Metadata.Name, x => SafeValue(x.Metadata.Name, x.OriginalValue));
            var newValues = entry.State == EntityState.Deleted ? null : entry.Properties.Where(x => x.IsModified || entry.State == EntityState.Added).ToDictionary(x => x.Metadata.Name, x => SafeValue(x.Metadata.Name, x.CurrentValue));
            AuditLogs.Add(new AuditLog { UserId = entry.Entity.UpdatedBy ?? entry.Entity.CreatedBy, Action = entry.State.ToString(), EntityType = entry.Metadata.ClrType.Name, EntityId = entry.Entity.Id.ToString(), OldValuesJson = oldValues is null ? null : JsonSerializer.Serialize(oldValues), NewValuesJson = newValues is null ? null : JsonSerializer.Serialize(newValues), Succeeded = true });
        }
        return await base.SaveChangesAsync(cancellationToken);
    }

    private static object? SafeValue(string name, object? value) => name.Contains("Token", StringComparison.OrdinalIgnoreCase) || name.Contains("Password", StringComparison.OrdinalIgnoreCase) || name.Contains("Path", StringComparison.OrdinalIgnoreCase) ? "***" : value;
}
