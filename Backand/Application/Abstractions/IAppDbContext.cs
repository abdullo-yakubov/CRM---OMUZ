using Domain.Entities;

namespace Application.Abstractions;

public interface IAppDbContext
{
    IQueryable<Student> Students { get; }
    IQueryable<StudentStatusHistory> StudentStatusHistories { get; }
    IQueryable<Group> Groups { get; }
    IQueryable<Course> Courses { get; }
    IQueryable<Enrollment> Enrollments { get; }
    IQueryable<StudentTransfer> StudentTransfers { get; }
    IQueryable<Schedule> Schedules { get; }
    IQueryable<Payment> Payments { get; }
    IQueryable<Branch> Branches { get; }
    IQueryable<Employee> Employees { get; }
    IQueryable<Teacher> Teachers { get; }
    IQueryable<Attendance> Attendances { get; }
    IQueryable<Grade> Grades { get; }
    IQueryable<Award> Awards { get; }
    IQueryable<Notification> Notifications { get; }
    IQueryable<Assessment> Assessments { get; }
    IQueryable<Lead> Leads { get; }
    IQueryable<RiskSnapshot> RiskSnapshots { get; }
    void Add<T>(T entity) where T : class;
    void Remove<T>(T entity) where T : class;
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken);
}

public interface ICurrentUser
{
    Guid? UserId { get; }
    Guid? BranchId { get; }
    bool IsSuperAdmin { get; }
    bool HasPermission(string permission);
}

public interface ITokenService
{
    Task<AuthTokens> CreateAsync(Guid userId, string userName, IEnumerable<string> roles, IEnumerable<string> permissions, IEnumerable<Guid> branches, Guid? familyId, CancellationToken cancellationToken);
    Task<AuthTokens?> RotateAsync(string refreshToken, CancellationToken cancellationToken);
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken);
}

public sealed record AuthTokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
