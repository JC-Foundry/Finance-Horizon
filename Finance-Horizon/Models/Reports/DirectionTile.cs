using FH.Data.Enums;
using Finance_Horizon.Helpers.Verdicts;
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
    /// Whether what the tile states is good news, from what its dimension declares. Null where no direction was
    /// reached.
    /// </summary>
    /// <remarks>
    /// Taken from the dimension rather than from the account type, because what counts as good news depends on what is
    /// being measured as well as on whose money it is. A rise is good for savings where it means growing and bad where
    /// it means below zero every month, and for a level that held, flat is the good news rather than the absence of
    /// any.
    /// </remarks>
    public bool? IsGoodNews => VerdictAnalysis.SentimentOf(Result);
}
