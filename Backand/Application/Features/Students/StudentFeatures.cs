using Application.Abstractions;
using Application.Common;
using Application.Dto;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Features.Students;

public sealed record GetStudentsQuery(int Page = 1, int PageSize = 20, string? Search = null, StudentStatus? Status = null, Guid? BranchId = null) : IRequest<PageResult<StudentDto>>;
public sealed record GetStudentQuery(Guid Id) : IRequest<StudentDto>;
public sealed record CreateStudentCommand(CreateStudentRequest Request) : IRequest<StudentDto>;
public sealed record UpdateStudentCommand(Guid Id, UpdateStudentRequest Request) : IRequest<StudentDto>;
public sealed record ArchiveStudentCommand(Guid Id) : IRequest;
public sealed record ChangeStudentStatusCommand(Guid Id, ChangeStudentStatusRequest Request) : IRequest;

public sealed class CreateStudentValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentValidator()
    {
        RuleFor(x => x.Request.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Request.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Request.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Request.Email));
        RuleFor(x => x.Request.BranchId).NotEmpty();
    }
}

public sealed class StudentHandlers(IAppDbContext db, ICurrentUser currentUser) :
    IRequestHandler<GetStudentsQuery, PageResult<StudentDto>>,
    IRequestHandler<GetStudentQuery, StudentDto>,
    IRequestHandler<CreateStudentCommand, StudentDto>,
    IRequestHandler<UpdateStudentCommand, StudentDto>,
    IRequestHandler<ArchiveStudentCommand>,
    IRequestHandler<ChangeStudentStatusCommand>
{
    public Task<PageResult<StudentDto>> Handle(GetStudentsQuery q, CancellationToken ct)
    {
        var query = Scoped(db.Students);
        if (q.BranchId.HasValue) query = query.Where(x => x.BranchId == q.BranchId);
        if (q.Status.HasValue) query = query.Where(x => x.Status == q.Status);
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = q.Search.Trim().ToLower();
            query = query.Where(x => x.FirstName.ToLower().Contains(term) || x.LastName.ToLower().Contains(term) || (x.Email != null && x.Email.ToLower().Contains(term)) || (x.Phone != null && x.Phone.Contains(term)));
        }
        var count = query.Count();
        var items = query.OrderBy(x => x.LastName).ThenBy(x => x.FirstName).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).Select(Map).ToList();
        return Task.FromResult(new PageResult<StudentDto>(items, q.Page, q.PageSize, count));
    }

    public Task<StudentDto> Handle(GetStudentQuery q, CancellationToken ct) => Task.FromResult(Map(Find(q.Id)));

    public async Task<StudentDto> Handle(CreateStudentCommand c, CancellationToken ct)
    {
        EnsureBranch(c.Request.BranchId);
        if (!string.IsNullOrWhiteSpace(c.Request.Email) && db.Students.Any(x => x.Email == c.Request.Email)) throw new ConflictException("Student email already exists.");
        if (!string.IsNullOrWhiteSpace(c.Request.PassportNumber) && db.Students.Any(x => x.PassportNumber == c.Request.PassportNumber)) throw new ConflictException("Passport number already exists.");
        var entity = new Student { FirstName = c.Request.FirstName.Trim(), LastName = c.Request.LastName.Trim(), Email = c.Request.Email?.Trim().ToLowerInvariant(), Phone = c.Request.Phone, PassportNumber = c.Request.PassportNumber, BirthDate = c.Request.BirthDate, BranchId = c.Request.BranchId, CreatedBy = currentUser.UserId };
        db.Add(entity);
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task<StudentDto> Handle(UpdateStudentCommand c, CancellationToken ct)
    {
        var entity = Find(c.Id);
        if (entity.Version != c.Request.Version) throw new ConflictException("The student was changed by another user.");
        entity.FirstName = c.Request.FirstName.Trim(); entity.LastName = c.Request.LastName.Trim(); entity.Email = c.Request.Email?.Trim().ToLowerInvariant(); entity.Phone = c.Request.Phone; entity.PassportNumber = c.Request.PassportNumber; entity.Address = c.Request.Address; entity.UpdatedAt = DateTimeOffset.UtcNow; entity.UpdatedBy = currentUser.UserId;
        await db.SaveChangesAsync(ct);
        return Map(entity);
    }

    public async Task Handle(ArchiveStudentCommand c, CancellationToken ct)
    {
        var entity = Find(c.Id); entity.IsDeleted = true; entity.DeletedAt = DateTimeOffset.UtcNow; entity.UpdatedBy = currentUser.UserId; await db.SaveChangesAsync(ct);
    }

    public async Task Handle(ChangeStudentStatusCommand c, CancellationToken ct)
    {
        var entity = Find(c.Id); entity.ChangeStatus(c.Request.Status, c.Request.Reason, currentUser.UserId ?? throw new ForbiddenException("Authenticated user required."));
        var history = entity.StatusHistory.Last(); history.Comment = c.Request.Comment; db.Add(history); await db.SaveChangesAsync(ct);
    }

    private IQueryable<Student> Scoped(IQueryable<Student> query) => currentUser.IsSuperAdmin ? query : currentUser.BranchId is Guid branch ? query.Where(x => x.BranchId == branch) : query.Where(_ => false);
    private Student Find(Guid id) => Scoped(db.Students).SingleOrDefault(x => x.Id == id) ?? throw new NotFoundException("Student not found.");
    private void EnsureBranch(Guid id) { if (!currentUser.IsSuperAdmin && currentUser.BranchId != id) throw new ForbiddenException("Branch access denied."); }
    private static StudentDto Map(Student x) => new(x.Id, x.FirstName, x.LastName, x.Email, x.Phone, x.Status, x.BranchId, x.Version);
}
