using Domain.Enums;

namespace Application.Dto;

public sealed record PageResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record StudentDto(Guid Id, string FirstName, string LastName, string? Email, string? Phone, StudentStatus Status, Guid BranchId, uint Version);
public sealed record CreateStudentRequest(string FirstName, string LastName, string? Email, string? Phone, string? PassportNumber, DateOnly? BirthDate, Guid BranchId);
public sealed record UpdateStudentRequest(string FirstName, string LastName, string? Email, string? Phone, string? PassportNumber, string? Address, uint Version);
public sealed record ChangeStudentStatusRequest(StudentStatus Status, string Reason, string? Comment);
public sealed record TransferStudentRequest(Guid ToGroupId, DateOnly TransferDate, string Reason);
public sealed record GroupDto(Guid Id, string Name, Guid CourseId, Guid BranchId, Guid? TeacherId, int Capacity, int ActiveStudents);
public sealed record CreateGroupRequest(string Name, Guid CourseId, Guid BranchId, Guid? TeacherId, DateOnly StartDate, DateOnly EndDate, int Capacity, string? Description);
public sealed record EnrollmentRequest(Guid StudentId, Guid CourseId, Guid GroupId, DateOnly EnrolledOn);
public sealed record ScheduleRequest(Guid GroupId, Guid CourseId, Guid TeacherId, Guid RoomId, Guid BranchId, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record LoginRequest(string UserName, string Password);
public sealed record RegisterRequest(string FirstName, string LastName, string Email, string Password, string? Phone, Guid BranchId);
public sealed record RefreshRequest(string? RefreshToken);
public sealed record UserInfoDto(Guid Id, string UserName, string? Email, IReadOnlyList<string> Roles, IReadOnlyList<string> Permissions, IReadOnlyList<Guid> Branches);
