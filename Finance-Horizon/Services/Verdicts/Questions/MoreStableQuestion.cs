using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Are my finances more stable than they were? Whether month-to-month swings are reducing, and months standing out are
/// becoming less frequent.
/// </summary>
/// <remarks>
/// Every account type is judged on how much it swings now against the same months a year earlier, rather than on which way
/// it is heading. Months that stood out over the last year are counted against the year before, across the types where
/// both years could be judged.
/// </remarks>
public class MoreStableQuestion : VerdictQuestion
{
    // Read alongside how much each swings, without deciding it
    private static readonly IReadOnlyList<string> Alongside =
    [
        SignalIdDictionary.UnusualMonths,
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.MonthlyMovement
    ];

    private static readonly VerdictDimension Savings =
        QuestionDimensions.Steadiness(SignalSubject.Savings, DimensionRole.Lead, Alongside);

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.Steadiness(SignalSubject.Debit, DimensionRole.Lead, Alongside);

    private static readonly VerdictDimension Cards =
        QuestionDimensions.Steadiness(SignalSubject.Credit, DimensionRole.Lead, Alongside);

    private static readonly VerdictReading MoreStable = new("more-stable", "More stable",
        "Your finances are more stable than they were.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading SteadierMoreStoodOut = new("steadier-more-stood-out",
        "Steadier, more months stood out",
        "Your finances swing less than they did, though more months have stood out.");

    private static readonly VerdictReading LessStable = new("less-stable", "Less stable",
        "Your finances are less stable than they were.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading SteadierAndLessSteady = new("steadier-and-less-steady", "Steadier and less steady",
        "Some of your finances are steadier than they were, and some are swinging more.");

    private static readonly VerdictReading FewerStoodOut = new("fewer-stood-out", "Fewer months standing out",
        "Your finances swing about as much as they did, with fewer months standing out.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading MoreStoodOut = new("more-stood-out", "More months standing out",
        "Your finances swing about as much as they did, but more months have stood out.")
        { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading AsStable = new("as-stable", "As stable",
        "Your finances are about as stable as they were.");

    public MoreStableQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.MoreStable,
        "Are my finances more stable than they were?",
        "Whether month-to-month swings are reducing, and months standing out are becoming less frequent.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var present = Present(results);

        // Judged on how much each swings, so falling is steadier and rising is swinging more
        var steadier = present.Count(r => r.Outcome == DimensionOutcome.Falling);
        var swingingMore = present.Count(r => r.Outcome == DimensionOutcome.Rising);
        var moreStoodOut = MoreMonthsStoodOut(present);

        if (steadier > 0 && swingingMore > 0)
            return SteadierAndLessSteady;

        if (swingingMore > 0)
            return LessStable;

        if (steadier > 0)
            return moreStoodOut > 0 ? SteadierMoreStoodOut : MoreStable;

        return moreStoodOut switch
        {
            < 0 => FewerStoodOut,
            > 0 => MoreStoodOut,
            _ => AsStable
        };
    }

    // How many more months stood out over the last year than the year before, across the types where both years could be
    // judged. Null where no type's could.
    private static int? MoreMonthsStoodOut(IEnumerable<DimensionResult> results)
    {
        var judged = results
            .Select(r => CountedFinding(r, SignalIdDictionary.UnusualMonths))
            .OfType<SignalFinding>()
            .Where(f => f.EarlierFlaggedMonths is not null)
            .ToList();

        return judged.Count == 0
            ? null
            : judged.Sum(f => f.FlaggedMonths.Count - f.EarlierFlaggedMonths!.Count);
    }
}
