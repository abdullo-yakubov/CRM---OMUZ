using Application.Abstractions;
using Application.Common;
using Application.Dto;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Features.Academic;

public sealed record GetGroupsQuery(int Page = 1, int PageSize = 20, Guid? BranchId = null) : IRequest<PageResult<GroupDto>>;
public sealed record CreateGroupCommand(CreateGroupRequest Request) : IRequest<GroupDto>;
public sealed record EnrollStudentCommand(EnrollmentRequest Request) : IRequest<Guid>;
public sealed record TransferStudentCommand(Guid StudentId, TransferStudentRequest Request) : IRequest<Guid>;

public sealed class CreateGroupValidator : AbstractValidator<CreateGroupCommand>
{
    public CreateGroupValidator() { RuleFor(x => x.Request.Name).NotEmpty(); RuleFor(x => x.Request.Capacity).GreaterThan(0); RuleFor(x => x.Request.EndDate).GreaterThanOrEqualTo(x => x.Request.StartDate); }
}

public sealed class AcademicHandlers(IAppDbContext db, ICurrentUser currentUser) :
    IRequestHandler<GetGroupsQuery, PageResult<GroupDto>>, IRequestHandler<CreateGroupCommand, GroupDto>, IRequestHandler<EnrollStudentCommand, Guid>, IRequestHandler<TransferStudentCommand, Guid>
{
    public Task<PageResult<GroupDto>> Handle(GetGroupsQuery q, CancellationToken ct)
    {
        var query = Scope(db.Groups); if (q.BranchId.HasValue) query = query.Where(x => x.BranchId == q.BranchId);
        var count = query.Count();
        var items = query.OrderBy(x => x.Name).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).Select(x => new GroupDto(x.Id, x.Name, x.CourseId, x.BranchId, x.TeacherId, x.Capacity, db.Enrollments.Count(e => e.GroupId == x.Id && e.Status == EnrollmentStatus.Active))).ToList();
        return Task.FromResult(new PageResult<GroupDto>(items, q.Page, q.PageSize, count));
    }

    public async Task<GroupDto> Handle(CreateGroupCommand c, CancellationToken ct)
    {
        EnsureBranch(c.Request.BranchId); if (!db.Courses.Any(x => x.Id == c.Request.CourseId)) throw new NotFoundException("Course not found.");
        var x = new Group { Name = c.Request.Name, CourseId = c.Request.CourseId, BranchId = c.Request.BranchId, TeacherId = c.Request.TeacherId, StartDate = c.Request.StartDate, EndDate = c.Request.EndDate, Capacity = c.Request.Capacity, Description = c.Request.Description, CreatedBy = currentUser.UserId };
        db.Add(x); await db.SaveChangesAsync(ct); return new GroupDto(x.Id, x.Name, x.CourseId, x.BranchId, x.TeacherId, x.Capacity, 0);
    }

    public async Task<Guid> Handle(EnrollStudentCommand c, CancellationToken ct)
    {
        var group = Group(c.Request.GroupId); _ = Student(c.Request.StudentId);
        if (group.CourseId != c.Request.CourseId) throw new ConflictException("Group does not belong to the course.");
        if (db.Enrollments.Any(x => x.StudentId == c.Request.StudentId && x.GroupId == c.Request.GroupId && x.Status == EnrollmentStatus.Active)) throw new ConflictException("Student is already enrolled.");
        EnsureCapacity(group);
        var enrollment = new Enrollment { StudentId = c.Request.StudentId, CourseId = c.Request.CourseId, GroupId = c.Request.GroupId, EnrolledOn = c.Request.EnrolledOn, CreatedBy = currentUser.UserId };
        db.Add(enrollment); await db.SaveChangesAsync(ct); return enrollment.Id;
    }

    public async Task<Guid> Handle(TransferStudentCommand c, CancellationToken ct)
    {
        _ = Student(c.StudentId);
        var active = db.Enrollments.SingleOrDefault(x => x.StudentId == c.StudentId && x.Status == EnrollmentStatus.Active) ?? throw new NotFoundException("Active enrollment not found.");
        if (active.GroupId == c.Request.ToGroupId) throw new ConflictException("Cannot transfer to the same group.");
        var target = Group(c.Request.ToGroupId); EnsureCapacity(target);
        var transfer = new StudentTransfer { StudentId = c.StudentId, FromGroupId = active.GroupId, ToGroupId = target.Id, TransferDate = c.Request.TransferDate, Reason = c.Request.Reason, CreatedBy = currentUser.UserId };
        await db.ExecuteInTransactionAsync(async token => { active.Status = EnrollmentStatus.Transferred; db.Add(new Enrollment { StudentId = c.StudentId, CourseId = target.CourseId, GroupId = target.Id, EnrolledOn = c.Request.TransferDate, CreatedBy = currentUser.UserId }); db.Add(transfer); await db.SaveChangesAsync(token); }, ct);
        return transfer.Id;
    }

    private IQueryable<Group> Scope(IQueryable<Group> q) => currentUser.IsSuperAdmin ? q : currentUser.BranchId is Guid b ? q.Where(x => x.BranchId == b) : q.Where(_ => false);
    private Group Group(Guid id) => Scope(db.Groups).SingleOrDefault(x => x.Id == id) ?? throw new NotFoundException("Group not found.");
    private Student Student(Guid id) => db.Students.SingleOrDefault(x => x.Id == id && (currentUser.IsSuperAdmin || x.BranchId == currentUser.BranchId)) ?? throw new NotFoundException("Student not found.");
    private void EnsureCapacity(Group g) { if (db.Enrollments.Count(x => x.GroupId == g.Id && x.Status == EnrollmentStatus.Active) >= g.Capacity && !currentUser.HasPermission("Groups.OverrideCapacity")) throw new ConflictException("Group capacity has been reached."); }
    private void EnsureBranch(Guid id) { if (!currentUser.IsSuperAdmin && currentUser.BranchId != id) throw new ForbiddenException("Branch access denied."); }
}
