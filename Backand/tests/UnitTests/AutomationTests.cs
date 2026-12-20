using Application.Abstractions;
using Application.Features.Analytics;
using Application.Features.Automation;
using Domain.Entities;
using Domain.Enums;

namespace UnitTests;

internal sealed class FakeDb : IAppDbContext
{
    public List<Student> StudentList { get; } = [];
    public List<Payment> PaymentList { get; } = [];
    public List<Lead> LeadList { get; } = [];
    public List<Notification> NotificationList { get; } = [];
    public List<RiskSnapshot> SnapshotList { get; } = [];
    public int Saves { get; private set; }

    public IQueryable<Student> Students => StudentList.AsQueryable();
    public IQueryable<Payment> Payments => PaymentList.AsQueryable();
    public IQueryable<Lead> Leads => LeadList.AsQueryable();
    public IQueryable<Notification> Notifications => NotificationList.AsQueryable();
    public IQueryable<RiskSnapshot> RiskSnapshots => SnapshotList.AsQueryable();
    public IQueryable<StudentStatusHistory> StudentStatusHistories => Array.Empty<StudentStatusHistory>().AsQueryable();
    public IQueryable<Group> Groups => Array.Empty<Group>().AsQueryable();
    public IQueryable<Course> Courses => Array.Empty<Course>().AsQueryable();
    public IQueryable<Enrollment> Enrollments => Array.Empty<Enrollment>().AsQueryable();
    public IQueryable<StudentTransfer> StudentTransfers => Array.Empty<StudentTransfer>().AsQueryable();
    public IQueryable<Schedule> Schedules => Array.Empty<Schedule>().AsQueryable();
    public IQueryable<Branch> Branches => Array.Empty<Branch>().AsQueryable();
    public IQueryable<Employee> Employees => Array.Empty<Employee>().AsQueryable();
    public IQueryable<Teacher> Teachers => Array.Empty<Teacher>().AsQueryable();
    public IQueryable<Attendance> Attendances => Array.Empty<Attendance>().AsQueryable();
    public IQueryable<Grade> Grades => Array.Empty<Grade>().AsQueryable();
    public IQueryable<Award> Awards => Array.Empty<Award>().AsQueryable();
    public IQueryable<Assessment> Assessments => Array.Empty<Assessment>().AsQueryable();

    public void Add<T>(T entity) where T : class { if (entity is Notification n) NotificationList.Add(n); else if (entity is RiskSnapshot r) SnapshotList.Add(r); }
    public void Remove<T>(T entity) where T : class { }
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { Saves++; return Task.FromResult(1); }
    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken) => action(cancellationToken);
}

public sealed class AutomationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static (FakeDb Db, Guid UserId) DebtorScenario()
    {
        var db = new FakeDb(); var user = Guid.NewGuid();
        var student = new Student { FirstName = "Ali", LastName = "Valiev", UserId = user, Status = StudentStatus.Active, BranchId = Guid.NewGuid() };
        db.StudentList.Add(student);
        db.PaymentList.Add(new Payment { StudentId = student.Id, Type = PaymentType.Charge, Status = PaymentStatus.Posted, Amount = 300m, BranchId = student.BranchId });
        db.PaymentList.Add(new Payment { StudentId = student.Id, Type = PaymentType.Receipt, Status = PaymentStatus.Posted, Amount = 100m, BranchId = student.BranchId });
        return (db, user);
    }

    [Fact]
    public async Task Debtor_gets_one_reminder_and_repeat_run_is_idempotent()
    {
        var (db, user) = DebtorScenario();
        var handler = new RunAutomationHandler(db);
        var first = await handler.Handle(new RunAutomationCommand(Now), default);
        var second = await handler.Handle(new RunAutomationCommand(Now.AddHours(1)), default);
        Assert.Equal(1, first.DebtReminders);
        Assert.Equal(0, second.DebtReminders);
        var n = Assert.Single(db.NotificationList);
        Assert.Equal(user, n.UserId);
        Assert.Contains("200", n.Body);
    }

    [Fact]
    public async Task Debtor_is_reminded_again_after_window()
    {
        var (db, _) = DebtorScenario();
        var handler = new RunAutomationHandler(db);
        await handler.Handle(new RunAutomationCommand(Now), default);
        db.NotificationList[0].CreatedAt = Now; // reminder created at Now
        var later = await handler.Handle(new RunAutomationCommand(Now + RunAutomationHandler.DebtWindow + TimeSpan.FromMinutes(1)), default);
        Assert.Equal(1, later.DebtReminders);
    }

    [Fact]
    public async Task Paid_up_or_userless_students_are_ignored()
    {
        var (db, _) = DebtorScenario();
        db.PaymentList.Add(new Payment { StudentId = db.StudentList[0].Id, Type = PaymentType.Receipt, Status = PaymentStatus.Posted, Amount = 200m, BranchId = db.StudentList[0].BranchId });
        db.StudentList.Add(new Student { FirstName = "No", LastName = "Account", Status = StudentStatus.Active, BranchId = Guid.NewGuid() });
        var result = await new RunAutomationHandler(db).Handle(new RunAutomationCommand(Now), default);
        Assert.Equal(0, result.DebtReminders);
        Assert.Empty(db.NotificationList); // snapshots may still be saved, but no notifications are created
    }

    [Fact]
    public async Task Overdue_open_lead_notifies_assignee_but_won_or_future_do_not()
    {
        var db = new FakeDb(); var owner = Guid.NewGuid(); var branch = Guid.NewGuid();
        db.LeadList.Add(new Lead { FullName = "Overdue", BranchId = branch, AssignedToUserId = owner, NextContactAt = Now.AddHours(-2), Status = LeadStatus.Contacted });
        db.LeadList.Add(new Lead { FullName = "Future", BranchId = branch, AssignedToUserId = owner, NextContactAt = Now.AddDays(1) });
        db.LeadList.Add(new Lead { FullName = "Done", BranchId = branch, AssignedToUserId = owner, NextContactAt = Now.AddDays(-1), Status = LeadStatus.Won });
        db.LeadList.Add(new Lead { FullName = "Unassigned", BranchId = branch, NextContactAt = Now.AddDays(-1) });
        var handler = new RunAutomationHandler(db);
        var result = await handler.Handle(new RunAutomationCommand(Now), default);
        Assert.Equal(1, result.LeadFollowUps);
        Assert.Equal("Lead follow-up: Overdue", Assert.Single(db.NotificationList).Title);
        Assert.Equal(0, (await handler.Handle(new RunAutomationCommand(Now.AddHours(1)), default)).LeadFollowUps);
    }
}

public sealed class RiskSnapshotTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static FakeDb OneActiveStudent()
    {
        var db = new FakeDb();
        db.StudentList.Add(new Student { FirstName = "Ali", LastName = "Valiev", Status = StudentStatus.Active, BranchId = Guid.NewGuid() });
        return db;
    }

    [Fact]
    public async Task Automation_records_one_snapshot_per_student_per_day()
    {
        var db = OneActiveStudent();
        var handler = new RunAutomationHandler(db);
        var first = await handler.Handle(new RunAutomationCommand(Now), default);
        var again = await handler.Handle(new RunAutomationCommand(Now.AddHours(3)), default);
        var nextDay = await handler.Handle(new RunAutomationCommand(Now.AddDays(1)), default);
        Assert.Equal(1, first.RiskSnapshots);
        Assert.Equal(0, again.RiskSnapshots);
        Assert.Equal(1, nextDay.RiskSnapshots);
        Assert.Equal(2, db.SnapshotList.Count);
    }

    [Fact]
    public async Task Inactive_students_get_no_snapshot()
    {
        var db = OneActiveStudent();
        db.StudentList[0].Status = StudentStatus.Left;
        var result = await new RunAutomationHandler(db).Handle(new RunAutomationCommand(Now), default);
        Assert.Equal(0, result.RiskSnapshots);
    }

    [Fact]
    public async Task Trend_aggregates_per_day_and_respects_branch_scope()
    {
        var db = new FakeDb(); var mine = Guid.NewGuid(); var other = Guid.NewGuid();
        var day = DateOnly.FromDateTime(Now.UtcDateTime);
        db.SnapshotList.Add(new RiskSnapshot { StudentId = Guid.NewGuid(), BranchId = mine, Day = day, Score = 20, Level = RiskLevel.Low });
        db.SnapshotList.Add(new RiskSnapshot { StudentId = Guid.NewGuid(), BranchId = mine, Day = day, Score = 80, Level = RiskLevel.High });
        db.SnapshotList.Add(new RiskSnapshot { StudentId = Guid.NewGuid(), BranchId = other, Day = day, Score = 100, Level = RiskLevel.High });
        var user = new BranchUser(mine);
        var points = await new GetRiskTrendHandler(db, user).Handle(new GetRiskTrendQuery(7, day), default);
        var p = Assert.Single(points);
        Assert.Equal(2, p.Students); Assert.Equal(50.0, p.AverageScore); Assert.Equal(1, p.HighRisk);
    }

    private sealed class BranchUser(Guid branch) : ICurrentUser
    {
        public Guid? UserId => null; public Guid? BranchId => branch; public bool IsSuperAdmin => false;
        public bool HasPermission(string permission) => true;
    }
}
