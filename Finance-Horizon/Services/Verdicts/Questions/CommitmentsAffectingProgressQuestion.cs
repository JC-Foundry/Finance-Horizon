using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Are rising commitments affecting my progress? Whether what recurring payments cost is rising while savings or current
/// accounts weaken over the same months.
/// </summary>
/// <remarks>
/// A few years of monthly figures cannot show one causing the other, so this only says the two are happening together, and
/// never that one is the reason for the other.
/// </remarks>
public class CommitmentsAffectingProgressQuestion : VerdictQuestion
{
    private static readonly IReadOnlyList<string> AccountVotes =
    [
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.ProjectedDirection
    ];

    // Without recurring payments there is nothing rising that could be affecting anything
    private static readonly VerdictDimension Commitments = QuestionDimensions.RecurringPayments(DimensionRole.Lead,
        [SignalIdDictionary.CommitmentCost]) with { IsRequired = true };

    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, AccountVotes);

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, AccountVotes);

    private static readonly VerdictReading MayBeAffecting = new("may-be-affecting-progress", "May be affecting progress",
        "Your recurring payments are rising while your savings or current accounts weaken, so they may be holding back " +
        "your progress.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading NotAffectingYet = new("not-affecting-yet", "Not affecting progress yet",
        "Your recurring payments are rising, but your savings and current accounts are holding up.");

    private static readonly VerdictReading NotRising = new("commitments-not-rising", "Commitments not rising",
        "Your recurring payments are not rising, so they are not holding back your progress.")
        { Sentiment = VerdictSentiment.Good };

    public CommitmentsAffectingProgressQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CommitmentsAffectingProgress,
        "Are rising commitments affecting my progress?",
        "Whether what recurring payments cost is rising while savings or current accounts weaken over the same months.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Commitments, Savings, CurrentAccounts];

    protected override VerdictReading? Read(DimensionResults results)
    {
        if (results[Commitments].Outcome != DimensionOutcome.Rising)
            return NotRising;

        // Weakening over the same months: heading the wrong way, or turning the wrong way recently
        var weakening = Present(results)
            .Where(r => r.Dimension != Commitments)
            .Any(r => IsWorsening(r, DirectionOf(r)) || IsWorsening(r, r.RecentDirection));

        return weakening ? MayBeAffecting : NotAffectingYet;
    }
}
