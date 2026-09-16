using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my wealth accumulating? Whether savings are building while current accounts stay healthy and steady.
/// </summary>
/// <remarks>
/// Reads savings and current accounts side by side, and never adds them together. Cards are left to the questions about
/// credit. No signal reads a level, so a healthy current account is one that is not falling and not swinging more than it
/// did; one steadily overdrawn would still read as healthy.
/// </remarks>
public class WealthAccumulatingQuestion : VerdictQuestion
{
    // Which way each is heading, from the signals that measure direction or compare stretches of months
    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.SameMonthsLastYear,
        SignalIdDictionary.Direction,
        SignalIdDictionary.SmoothedDirection
    ];

    private static readonly IReadOnlyList<string> Caveats =
    [
        SignalIdDictionary.Steadiness,
        SignalIdDictionary.UnusualMonths
    ];

    // Without savings there is nothing that could be accumulating
    private static readonly VerdictDimension Savings =
        QuestionDimensions.Savings(DimensionRole.Lead, Votes, Caveats) with { IsRequired = true };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes, Caveats);

    private static readonly VerdictReading Accumulating = new("accumulating", "Accumulating",
        "Your wealth is accumulating.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading AccumulatingLessSettled = new("accumulating-less-settled",
        "Accumulating, less settled",
        "Your wealth is accumulating, though your current accounts are swinging more than they were.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading SavingsGrowingCurrentFalling = new("savings-growing-current-falling",
        "Savings growing, current accounts falling",
        "Your savings are growing while your current accounts run down.");

    private static readonly VerdictReading Holding = new("holding", "Holding",
        "Your wealth is holding steady rather than accumulating.");

    private static readonly VerdictReading Slipping = new("slipping", "Slipping",
        "Your current accounts are running down while your savings stand still.")
        { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading NotAccumulating = new("not-accumulating", "Not accumulating",
        "You are drawing on your savings.") { Sentiment = VerdictSentiment.Bad };

    public WealthAccumulatingQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.WealthAccumulating,
        "Is my wealth accumulating?",
        "Whether savings are building while current accounts stay healthy and steady, without adding balances together.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var current = results[CurrentAccounts];

        // Only where how much they swing could be judged at all
        var currentSwingingMore =
            ClearConclusion(current, SignalIdDictionary.Steadiness) == SignalConclusion.SwingingMore;

        return (results[Savings].Outcome, current.Outcome) switch
        {
            (DimensionOutcome.Rising, DimensionOutcome.Falling) => SavingsGrowingCurrentFalling,
            (DimensionOutcome.Rising, not DimensionOutcome.Absent) when currentSwingingMore => AccumulatingLessSettled,
            (DimensionOutcome.Rising, _) => Accumulating,
            (DimensionOutcome.Flat, DimensionOutcome.Falling) => Slipping,
            (DimensionOutcome.Flat, _) => Holding,
            (DimensionOutcome.Falling, _) => NotAccumulating,
            _ => null
        };
    }
}
