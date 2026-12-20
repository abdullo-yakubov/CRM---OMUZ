using Application.Abstractions;
using Application.Common;
using Application.Dto;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Features.Leads;

public sealed record LeadDto(Guid Id, string FullName, string? Phone, string? Email, string? Source, LeadStatus Status, Guid BranchId, Guid? InterestedCourseId, DateTimeOffset? NextContactAt, Guid? ConvertedStudentId, uint Version);
public sealed record CreateLeadRequest(string FullName, string? Phone, string? Email, string? Source, Guid BranchId, Guid? InterestedCourseId, DateTimeOffset? NextContactAt, string? Notes);
public sealed record ChangeLeadStatusRequest(LeadStatus Status, string? LostReason);

public sealed record GetLeadsQuery(int Page = 1, int PageSize = 20, LeadStatus? Status = null, string? Search = null) : IRequest<PageResult<LeadDto>>;
public sealed record CreateLeadCommand(CreateLeadRequest Request) : IRequest<LeadDto>;
public sealed record ChangeLeadStatusCommand(Guid Id, ChangeLeadStatusRequest Request) : IRequest;
public sealed record ConvertLeadCommand(Guid Id) : IRequest<Guid>;

public sealed class CreateLeadValidator : AbstractValidator<CreateLeadCommand>
{
    public CreateLeadValidator()
    {
        RuleFor(x => x.Request.FullName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Request.BranchId).NotEmpty();
        RuleFor(x => x.Request.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Request.Email));
        RuleFor(x => x.Request).Must(r => !string.IsNullOrWhiteSpace(r.Phone) || !string.IsNullOrWhiteSpace(r.Email)).WithMessage("Phone or email is required.");
    }
}

public sealed class LeadHandlers(IAppDbContext db, ICurrentUser user) :
    IRequestHandler<GetLeadsQuery, PageResult<LeadDto>>,
    IRequestHandler<CreateLeadCommand, LeadDto>,
    IRequestHandler<ChangeLeadStatusCommand>,
    IRequestHandler<ConvertLeadCommand, Guid>
{
    public Task<PageResult<LeadDto>> Handle(GetLeadsQuery q, CancellationToken ct)
    {
        var query = Scoped();
        if (q.Status.HasValue) query = query.Where(x => x.Status == q.Status);
        if (!string.IsNullOrWhiteSpace(q.Search)) { var t = q.Search.Trim().ToLower(); query = query.Where(x => x.FullName.ToLower().Contains(t) || (x.Phone != null && x.Phone.Contains(t))); }
        var count = query.Count();
        var items = query.OrderByDescending(x => x.CreatedAt).Skip((q.Page - 1) * q.PageSize).Take(q.PageSize).ToList().Select(Map).ToList();
        return Task.FromResult(new PageResult<LeadDto>(items, q.Page, q.PageSize, count));
    }

    public async Task<LeadDto> Handle(CreateLeadCommand c, CancellationToken ct)
    {
        var r = c.Request;
        if (!user.IsSuperAdmin && user.BranchId != r.BranchId) throw new ForbiddenException("Branch access denied.");
        var lead = new Lead { FullName = r.FullName.Trim(), Phone = r.Phone?.Trim(), Email = r.Email?.Trim().ToLowerInvariant(), Source = r.Source?.Trim(), BranchId = r.BranchId, InterestedCourseId = r.InterestedCourseId, NextContactAt = r.NextContactAt, Notes = r.Notes, AssignedToUserId = user.UserId, CreatedBy = user.UserId };
        db.Add(lead);
        await db.SaveChangesAsync(ct);
        return Map(lead);
    }

    public async Task Handle(ChangeLeadStatusCommand c, CancellationToken ct)
    {
        var lead = Find(c.Id);
        try { lead.ChangeStatus(c.Request.Status, c.Request.LostReason); } catch (InvalidOperationException e) { throw new ConflictException(e.Message); }
        lead.UpdatedBy = user.UserId;
        await db.SaveChangesAsync(ct);
    }

    public async Task<Guid> Handle(ConvertLeadCommand c, CancellationToken ct)
    {
        var lead = Find(c.Id);
        var parts = lead.FullName.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var student = new Student { FirstName = parts[0], LastName = parts.Length > 1 ? parts[1] : "-", Email = lead.Email, Phone = lead.Phone, BranchId = lead.BranchId, CreatedBy = user.UserId };
        if (!string.IsNullOrWhiteSpace(student.Email) && db.Students.Any(x => x.Email == student.Email)) throw new ConflictException("Student email already exists.");
        try { lead.MarkConverted(student.Id); } catch (InvalidOperationException e) { throw new ConflictException(e.Message); }
        lead.UpdatedBy = user.UserId;
        db.Add(student); // one SaveChanges = one transaction: student and lead update commit together
        await db.SaveChangesAsync(ct);
        return student.Id;
    }

    private IQueryable<Lead> Scoped() => user.IsSuperAdmin ? db.Leads : user.BranchId is Guid b ? db.Leads.Where(x => x.BranchId == b) : db.Leads.Where(_ => false);
    private Lead Find(Guid id) => Scoped().SingleOrDefault(x => x.Id == id) ?? throw new NotFoundException("Lead not found.");
    private static LeadDto Map(Lead x) => new(x.Id, x.FullName, x.Phone, x.Email, x.Source, x.Status, x.BranchId, x.InterestedCourseId, x.NextContactAt, x.ConvertedStudentId, x.Version);
}
