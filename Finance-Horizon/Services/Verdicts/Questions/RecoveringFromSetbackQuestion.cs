using Finance_Horizon.Enums;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Am I recovering from a recent setback? Whether a large adverse month was temporary and the underlying position is
/// rebuilding.
/// </summary>
/// <remarks>
/// Reads every account type. A setback is the latest month in the last year that stood out the wrong way: a fall for
/// savings and current accounts, and a rise in what is owed on cards. It is being recovered from where things have moved
/// the right way since, and it is too soon to tell where it fell in the last few months.
/// </remarks>
public class RecoveringFromSetbackQuestion : VerdictQuestion
{
    // A setback this recent has had too few months since for recovery to show
    private const int MonthsToShowRecovery = 3;

    // The smoothed and month-by-month view of rebuilding, over the last six months
    private const int RebuildingMonths = 6;

    private enum Recovery
    {
        Unclear,
        NoSetback,
        Recovering,
        NotRecovering,
        TooSoon
    }

    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.MonthlyMovement,
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.PeriodComparison
    ];

    private static readonly IReadOnlyList<string> Caveats = [SignalIdDictionary.UnusualMonths];

    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Votes, Caveats);

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes, Caveats);

    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Votes, Caveats);

    private static readonly VerdictReading Recovering = new("recovering", "Recovering",
        "You appear to be recovering from a recent setback.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading NotRecovering = new("not-recovering", "Not recovering yet",
        "You do not appear to be recovering from a recent setback yet.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading TooSoon = new("too-soon", "Too soon to tell",
        "It is too soon to tell whether you are recovering from a recent setback.");

    private static readonly VerdictReading NoSetback = new("no-setback", "No recent setback",
        "There has been no setback in the last year to recover from.") { Sentiment = VerdictSentiment.Good };

    public RecoveringFromSetbackQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.RecoveringFromSetback,
        "Am I recovering from a recent setback?",
        "Whether a large adverse month was temporary and the underlying position is rebuilding.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var recoveries = Present(results).Select(RecoveryOf).ToList();

        if (recoveries.Contains(Recovery.NotRecovering))
            return NotRecovering;

        if (recoveries.Contains(Recovery.TooSoon))
            return TooSoon;

        if (recoveries.Contains(Recovery.Recovering))
            return Recovering;

        // No setback only where every type's months could be judged
        return recoveries.All(r => r == Recovery.NoSetback) ? NoSetback : null;
    }

    private static Recovery RecoveryOf(DimensionResult result)
    {
        // Months that could not be judged say nothing either way about a setback
        if (CountedFinding(result, SignalIdDictionary.UnusualMonths) is not { } unusual)
            return Recovery.Unclear;

        var setback = unusual.FlaggedMonths
            .Where(f => IsWorsening(result, f.Change > 0 ? TrendDirection.Rising : TrendDirection.Falling))
            .MaxBy(f => f.Month);

        if (setback is null)
            return Recovery.NoSetback;

        if (setback.Month > unusual.AsAt.AddMonths(-MonthsToShowRecovery))
            return Recovery.TooSoon;

        // Rebuilding since: the recent months better than those before, or the smoothed figure or most months heading the
        // right way
        TrendDirection?[] since =
        [
            ClearDirection(result, SignalIdDictionary.PeriodComparison, VerdictAnalysis.RecentHorizonMonths),
            ClearDirection(result, SignalIdDictionary.SmoothedDirection, RebuildingMonths),
            ClearDirection(result, SignalIdDictionary.MonthlyMovement, RebuildingMonths)
        ];

        if (since.Any(d => IsImprovement(result, d)))
            return Recovery.Recovering;

        // Not recovering where the months since clearly went no better, and unclear where none of them could be read
        return since.Any(d => d is not null) ? Recovery.NotRecovering : Recovery.Unclear;
    }
}
