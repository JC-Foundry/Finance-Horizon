using FH.Data.Enums;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;
using JC.Core.Extensions;

namespace Finance_Horizon.Models.Reports;

/// <summary>One kind of money's direction, as the Dashboard and Financial Verdicts show it.</summary>
/// <param name="Result">
/// The type judged exactly as every verdict judges it, so the tile states the same direction as the answers beside it.
/// </param>
/// <param name="Sparkline">The smoothed total across the last year, oldest first, for its shape alone.</param>
public sealed record DirectionTile(AccountType Type, DimensionResult Result, IReadOnlyList<decimal> Sparkline)
{
    public string Title => Type.ToDisplayName();

    /// <summary>
    /// Whether the direction is good news: a rise is, for every type but credit, where it is more owed. Null where
    /// nothing is heading anywhere, or no direction was reached.
    /// </summary>
    public bool? IsGoodNews => Result.Outcome switch
    {
        DimensionOutcome.Rising => !Type.IsCredit(),
        DimensionOutcome.Falling => Type.IsCredit(),
        _ => null
    };
}
