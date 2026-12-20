using Application.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Domain.Services;
using MediatR;

namespace Application.Features.Finance;

public sealed record DebtorDto(Guid StudentId, string FullName, Guid BranchId, decimal Debt);
public sealed record GetDebtorsQuery(int Take = 50) : IRequest<IReadOnlyList<DebtorDto>>;

public static class StudentBalances
{
    /// <summary>Net debt per student (positive = owes) over the given scoped students, computed from posted payments only.</summary>
    public static Dictionary<Guid, decimal> DebtByStudent(IAppDbContext db, IQueryable<Student> students)
    {
        var ids = students.Select(x => x.Id);
        var rows = db.Payments
            .Where(p => p.Status == PaymentStatus.Posted && ids.Contains(p.StudentId))
            .GroupBy(p => new { p.StudentId, p.Type })
            .Select(g => new { g.Key.StudentId, g.Key.Type, Sum = g.Sum(p => p.Amount) })
            .ToList();
        return rows.GroupBy(r => r.StudentId).ToDictionary(g => g.Key, g => g.Sum(r => Ledger.DebtEffect(r.Type, PaymentStatus.Posted, r.Sum)));
    }

    public static IQueryable<Student> Scoped(IAppDbContext db, ICurrentUser user) =>
        user.IsSuperAdmin ? db.Students : user.BranchId is Guid branch ? db.Students.Where(x => x.BranchId == branch) : db.Students.Where(_ => false);
}

public sealed class GetDebtorsHandler(IAppDbContext db, ICurrentUser user) : IRequestHandler<GetDebtorsQuery, IReadOnlyList<DebtorDto>>
{
    public Task<IReadOnlyList<DebtorDto>> Handle(GetDebtorsQuery q, CancellationToken ct)
    {
        var students = StudentBalances.Scoped(db, user);
        var debts = StudentBalances.DebtByStudent(db, students);
        var owing = debts.Where(x => x.Value > 0).OrderByDescending(x => x.Value).Take(Math.Clamp(q.Take, 1, 200)).ToList();
        var keys = owing.Select(x => x.Key).ToList();
        var names = students.Where(s => keys.Contains(s.Id)).Select(s => new { s.Id, s.FirstName, s.LastName, s.BranchId }).ToDictionary(s => s.Id);
        IReadOnlyList<DebtorDto> result = owing.Where(x => names.ContainsKey(x.Key)).Select(x => { var s = names[x.Key]; return new DebtorDto(s.Id, $"{s.LastName} {s.FirstName}", s.BranchId, x.Value); }).ToList();
        return Task.FromResult(result);
    }
}
