using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Are my recurring commitments becoming a problem? Whether what recurring payments cost is increasing and beginning to
/// pressure the accounts.
/// </summary>
/// <remarks>
/// Led by what recurring payments cost. Current accounts and savings support it: commitments rising while either weakens
/// may be becoming a problem, and rising while both hold up is not pressing yet. Every change in cost counts, since prices
/// are exact.
/// </remarks>
public class CommitmentsProblemQuestion : VerdictQuestion
{
    private static readonly IReadOnlyList<string> AccountVotes =
    [
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.Direction,
        SignalIdDictionary.ProjectedDirection
    ];

    // Without recurring payments there is nothing that could become a problem
    private static readonly VerdictDimension Commitments = QuestionDimensions.RecurringPayments(DimensionRole.Lead,
        [SignalIdDictionary.CommitmentCost]) with { IsRequired = true };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Supporting, AccountVotes);

    private static readonly VerdictDimension Savings =
        QuestionDimensions.Savings(DimensionRole.Supporting, AccountVotes);

    private static readonly VerdictReading MayBeBecomingAProblem = new("may-be-becoming-a-problem",
        "May be becoming a problem",
        "Your recurring payments are rising while your accounts weaken, so they may be becoming a problem.")
        { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading RisingNotPressing = new("rising-not-pressing", "Rising, not pressing yet",
        // Says which reading of weakening this is, since question 12 counts a recent turn as weakening too and the two
        // answers sit on one page
        "Your recurring payments are rising, though your accounts are not weakening over the longer run.");

    private static readonly VerdictReading NotAProblem = new("not-a-problem", "Not a problem",
        "Your recurring payments are holding steady, so they are not becoming a problem.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading ComingDown = new("coming-down", "Coming down",
        "Your recurring payments are coming down.") { Sentiment = VerdictSentiment.Good };

    public CommitmentsProblemQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CommitmentsProblem,
        "Are my recurring commitments becoming a problem?",
        "Whether what recurring payments cost is increasing and beginning to pressure the accounts.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Commitments, CurrentAccounts, Savings];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var accountsWeakening = new[] { results[CurrentAccounts], results[Savings] }
            .Any(r => IsWorsening(r, DirectionOf(r)));

        return results[Commitments].Outcome switch
        {
            DimensionOutcome.Rising => accountsWeakening ? MayBeBecomingAProblem : RisingNotPressing,
            DimensionOutcome.Flat => NotAProblem,
            DimensionOutcome.Falling => ComingDown,
            _ => null
        };
    }
}
