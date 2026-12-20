using Domain.Enums;

namespace Domain.Services;

public sealed record RiskInput(int AttendanceTotal, int Absent, int Late, decimal? AverageScorePercent, decimal Debt);
public sealed record RiskAssessment(int Score, RiskLevel Level, IReadOnlyList<string> Factors);

/// <summary>Deterministic churn/performance risk score, 0-100. Weights: absences 40, grades 30, debt 20, lateness 10.</summary>
public static class StudentRisk
{
    public const int MinAttendanceSample = 3;
    public const decimal HeavyDebtThreshold = 500m;
    public const decimal PassingPercent = 70m;

    public static RiskAssessment Assess(RiskInput input)
    {
        var factors = new List<string>();
        double score = 0;

        if (input.AttendanceTotal >= MinAttendanceSample)
        {
            var absentRate = (double)input.Absent / input.AttendanceTotal;
            var lateRate = (double)input.Late / input.AttendanceTotal;
            score += Math.Min(1, absentRate / 0.4) * 40; // 40% absences saturates the factor
            score += Math.Min(1, lateRate / 0.5) * 10;
            if (absentRate >= 0.2) factors.Add("frequent-absence");
            if (lateRate >= 0.3) factors.Add("frequent-lateness");
        }

        if (input.AverageScorePercent is decimal avg && avg < PassingPercent)
        {
            score += (double)Math.Clamp((PassingPercent - avg) / PassingPercent, 0m, 1m) * 30;
            factors.Add("low-grades");
        }

        if (input.Debt > 0)
        {
            score += input.Debt >= HeavyDebtThreshold ? 20 : 10;
            factors.Add(input.Debt >= HeavyDebtThreshold ? "heavy-debt" : "debt");
        }

        var rounded = (int)Math.Round(Math.Clamp(score, 0, 100));
        var level = rounded >= 60 ? RiskLevel.High : rounded >= 30 ? RiskLevel.Medium : RiskLevel.Low;
        return new RiskAssessment(rounded, level, factors);
    }
}
