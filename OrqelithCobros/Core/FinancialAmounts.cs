namespace OrqelithCobros.Core;

internal static class FinancialAmounts
{
    internal const decimal Maximum = 9999999999999999.99m;

    internal static bool IsValid(decimal amount) =>
        amount > 0 && amount <= Maximum && decimal.Round(amount, 2) == amount;
}
