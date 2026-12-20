using Domain.Entities;
using Domain.Enums;
using Domain.Services;

namespace UnitTests;

public sealed class LeadTests
{
    private static Lead NewLead(LeadStatus status = LeadStatus.New) => new() { FullName = "Ali Valiev", Phone = "+992900000000", BranchId = Guid.NewGuid(), Status = status };

    [Fact]
    public void Happy_path_converts_to_won()
    {
        var lead = NewLead();
        lead.ChangeStatus(LeadStatus.Contacted);
        lead.ChangeStatus(LeadStatus.TrialScheduled);
        var student = Guid.NewGuid();
        lead.MarkConverted(student);
        Assert.Equal(LeadStatus.Won, lead.Status);
        Assert.Equal(student, lead.ConvertedStudentId);
    }

    [Theory]
    [InlineData(LeadStatus.New, LeadStatus.TrialScheduled)]
    [InlineData(LeadStatus.Won, LeadStatus.Lost)]
    [InlineData(LeadStatus.Lost, LeadStatus.Contacted)]
    public void Invalid_transition_is_rejected(LeadStatus from, LeadStatus to)
    {
        var lead = NewLead(from);
        Assert.Throws<InvalidOperationException>(() => lead.ChangeStatus(to, "x"));
        Assert.Equal(from, lead.Status);
    }

    [Fact] public void Won_cannot_be_set_directly() => Assert.Throws<InvalidOperationException>(() => NewLead(LeadStatus.Contacted).ChangeStatus(LeadStatus.Won));
    [Fact] public void Lost_requires_reason() => Assert.Throws<InvalidOperationException>(() => NewLead().ChangeStatus(LeadStatus.Lost, " "));
    [Fact] public void New_lead_cannot_be_converted() => Assert.Throws<InvalidOperationException>(() => NewLead().MarkConverted(Guid.NewGuid()));
}

public sealed class LedgerTests
{
    [Theory]
    [InlineData(PaymentType.Charge, PaymentStatus.Posted, 100, 100)]
    [InlineData(PaymentType.Receipt, PaymentStatus.Posted, 40, -40)]
    [InlineData(PaymentType.Discount, PaymentStatus.Posted, 10, -10)]
    [InlineData(PaymentType.Refund, PaymentStatus.Posted, 25, 25)]
    [InlineData(PaymentType.Adjustment, PaymentStatus.Posted, -5, -5)]
    [InlineData(PaymentType.Reversal, PaymentStatus.Posted, 100, 0)]
    [InlineData(PaymentType.Charge, PaymentStatus.Draft, 100, 0)]
    [InlineData(PaymentType.Receipt, PaymentStatus.Reversed, 40, 0)]
    public void Debt_effect_follows_accounting_rules(PaymentType type, PaymentStatus status, double amount, double expected) =>
        Assert.Equal((decimal)expected, Ledger.DebtEffect(type, status, (decimal)amount));
}

public sealed class StudentRiskTests
{
    [Fact]
    public void Healthy_student_is_low_risk()
    {
        var r = StudentRisk.Assess(new RiskInput(20, 0, 1, 90m, 0m));
        Assert.Equal(RiskLevel.Low, r.Level);
        Assert.Empty(r.Factors);
    }

    [Fact]
    public void Small_attendance_sample_is_ignored()
    {
        var r = StudentRisk.Assess(new RiskInput(2, 2, 0, null, 0m));
        Assert.Equal(0, r.Score);
    }

    [Fact]
    public void Absences_grades_and_heavy_debt_give_high_risk()
    {
        var r = StudentRisk.Assess(new RiskInput(10, 5, 2, 40m, 800m));
        Assert.Equal(RiskLevel.High, r.Level);
        Assert.Contains("frequent-absence", r.Factors);
        Assert.Contains("low-grades", r.Factors);
        Assert.Contains("heavy-debt", r.Factors);
        Assert.InRange(r.Score, 60, 100);
    }

    [Fact]
    public void Score_is_capped_at_100() => Assert.InRange(StudentRisk.Assess(new RiskInput(10, 6, 4, 0m, 9999m)).Score, 90, 100);

    [Fact]
    public void Light_debt_alone_is_low_but_flagged()
    {
        var r = StudentRisk.Assess(new RiskInput(0, 0, 0, null, 50m));
        Assert.Equal(RiskLevel.Low, r.Level);
        Assert.Contains("debt", r.Factors);
    }
}
