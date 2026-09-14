using FH.Data.Enums;
using Finance_Horizon.Enums;
using JC.Core.Extensions;

namespace Finance_Horizon.Models.Reports;

/// <summary>One kind of money's direction, as the Dashboard shows it.</summary>
/// <param name="Judgement">Null where there is not yet enough history to judge.</param>
/// <param name="Sparkline">The smoothed total across the year the direction is judged within, oldest first.</param>
public sealed record DirectionTile(AccountType Type, DirectionJudgement? Judgement, IReadOnlyList<decimal> Sparkline)
{
    public string Title => Type.ToDisplayName();

    /// <summary>
    /// Whether the direction is good news: a rise is, for every type but credit, where it is more owed. Null where
    /// nothing is heading anywhere, or nothing could be judged.
    /// </summary>
    public bool? IsGoodNews => Judgement?.Direction switch
    {
        TrendDirection.Rising => !Type.IsCredit(),
        TrendDirection.Falling => Type.IsCredit(),
        _ => null
    };
}
