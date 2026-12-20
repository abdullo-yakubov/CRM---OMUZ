using Domain.Enums;

namespace Domain.Services;

/// <summary>Pure accounting rules: how a payment record moves a student's debt (positive = student owes).</summary>
public static class Ledger
{
    public static decimal DebtEffect(PaymentType type, PaymentStatus status, decimal amount)
    {
        if (status != PaymentStatus.Posted) return 0m;
        return type switch
        {
            PaymentType.Charge or PaymentType.Refund => amount,
            PaymentType.Receipt or PaymentType.Discount => -amount,
            PaymentType.Adjustment => amount, // signed by the operator
            _ => 0m // Reversal rows are neutral: the reversed original is flagged Reversed and excluded above
        };
    }
}
