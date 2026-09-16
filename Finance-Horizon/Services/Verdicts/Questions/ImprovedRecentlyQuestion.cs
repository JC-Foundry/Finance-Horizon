using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Has my financial position improved recently? The last 6 months against the 6 before, backed by the underlying trend.
/// </summary>
/// <remarks>
/// Reads every account type. A type has improved where its last 6 months are better than the 6 before, which means higher
/// for savings and current accounts and lower for what is owed on cards, and where its longer direction does not point
/// the wrong way.
/// </remarks>
public class ImprovedRecentlyQuestion : VerdictQuestion
{
    // The stretch recent means for this question: the last six months, against the six before
    private const int RecentMonths = 6;

    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.Direction,
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.MonthlyMovement
    ];

    // Each subject is described by the comparison this question turns on, not by which way it is heading, so the answer
    // reads as one about the last six months rather than as the same three sentences every other question prints
    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = RecentMonths };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes)
            with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = RecentMonths };

    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = RecentMonths };

    private static readonly VerdictReading Improved = new("improved", "Improved",
        "Your financial position has improved over the last 6 months.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading BetterNotYetATrend = new("better-not-yet-a-trend", "Better, not yet a trend",
        "Your last 6 months are better than the 6 before, though the longer trend does not back it up yet.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading Weakened = new("weakened", "Weakened",
        "Your financial position has weakened over the last 6 months.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading ImprovedAndWeakened = new("improved-and-weakened", "Better and worse",
        "Your financial position has improved in some ways and weakened in others over the last 6 months.");

    private static readonly VerdictReading MuchTheSame = new("much-the-same", "Much the same",
        "Your financial position is much the same as in the 6 months before.");

    public ImprovedRecentlyQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.ImprovedRecently,
        "Has my financial position improved recently?",
        "The last 6 months against the 6 before, backed by the underlying trend.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var present = Present(results);
        int improved = 0, betterAlone = 0, weakened = 0, unchanged = 0;

        foreach (var result in present)
        {
            var againstBefore = ClearDirection(result, SignalIdDictionary.PeriodComparison, RecentMonths);
            var trend = DirectionOf(result);

            if (IsImprovement(result, againstBefore))
            {
                // Backed where the longer direction does not point the wrong way
                if (IsWorsening(result, trend))
                    betterAlone++;
                else
                    improved++;
            }
            else if (IsWorsening(result, againstBefore) && !IsImprovement(result, trend))
                weakened++;
            else if (againstBefore == TrendDirection.Flat)
                unchanged++;
        }

        if (weakened > 0)
            return improved + betterAlone > 0 ? ImprovedAndWeakened : Weakened;

        if (improved > 0)
            return Improved;

        if (betterAlone > 0)
            return BetterNotYetATrend;

        return unchanged == present.Count ? MuchTheSame : null;
    }
}
