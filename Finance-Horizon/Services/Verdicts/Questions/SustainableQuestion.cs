using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my current trajectory sustainable? Whether current improvement or deterioration looks likely to persist.
/// </summary>
/// <remarks>
/// Reads every account type, and recurring payments alongside. A type's trajectory looks set to continue where the
/// projection heads the same way as the smoothed past, the figure is not swinging more than it did, and no recent month
/// stood out. Which way the trajectory heads is not the question: a falling figure set to keep falling is set to continue.
/// </remarks>
public class SustainableQuestion : VerdictQuestion
{
    // A month standing out in this stretch unsettles whether the trajectory will hold
    private const int RecentMonths = 6;

    // The projection read furthest ahead first
    private static readonly int[] ProjectionHorizons = [12, 6];

    private enum Course
    {
        Unclear,
        Continuing,
        NotContinuing
    }

    private static readonly IReadOnlyList<string> AccountVotes =
    [
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.ProjectedDirection
    ];

    private static readonly IReadOnlyList<string> AccountCaveats =
    [
        SignalIdDictionary.Steadiness,
        SignalIdDictionary.UnusualMonths
    ];

    private static readonly VerdictDimension Savings =
        QuestionDimensions.Savings(DimensionRole.Lead, AccountVotes, AccountCaveats)
        with { Framing = DimensionFraming.Projection };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, AccountVotes, AccountCaveats)
        with { Framing = DimensionFraming.Projection };

    private static readonly VerdictDimension Cards =
        QuestionDimensions.Cards(DimensionRole.Lead, AccountVotes, AccountCaveats)
        with { Framing = DimensionFraming.Projection };

    private static readonly VerdictDimension Commitments =
        QuestionDimensions.RecurringPayments(DimensionRole.Supporting, [SignalIdDictionary.CommitmentCost]);

    private static readonly VerdictReading SetToContinue = new("set-to-continue", "Set to continue",
        "Your current trajectory looks set to continue.");

    private static readonly VerdictReading SetToContinueCommitmentsRising = new("set-to-continue-commitments-rising",
        "Set to continue, commitments rising",
        "Your current trajectory looks set to continue, though your recurring payments are creeping up.");

    private static readonly VerdictReading PartlySetToContinue = new("partly-set-to-continue", "Partly set to continue",
        "Some of your current trajectory looks set to continue, and some does not.");

    private static readonly VerdictReading UnlikelyToHold = new("unlikely-to-hold", "Unlikely to hold",
        "Your current trajectory looks unlikely to hold.");

    public SustainableQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.Sustainable,
        "Is my current trajectory sustainable?",
        "Whether current improvement or deterioration looks likely to persist.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } =
        [Savings, CurrentAccounts, Cards, Commitments];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var courses = Present(results).Where(r => r.Dimension != Commitments).Select(CourseOf).ToList();

        var continuing = courses.Contains(Course.Continuing);
        var notContinuing = courses.Contains(Course.NotContinuing);

        if (continuing && notContinuing)
            return PartlySetToContinue;

        if (notContinuing)
            return UnlikelyToHold;

        // Set to continue only where every type's projection could be read
        if (!courses.All(c => c == Course.Continuing))
            return null;

        return results[Commitments].Outcome == DimensionOutcome.Rising
            ? SetToContinueCommitmentsRising
            : SetToContinue;
    }

    private static Course CourseOf(DimensionResult result)
    {
        // A projection that could not be read clearly says nothing either way about whether the trajectory holds
        if (ClearDirection(result, SignalIdDictionary.ProjectedDirection, ProjectionHorizons) is not { } projected)
            return Course.Unclear;

        var smoothed = ClearDirection(result, SignalIdDictionary.SmoothedDirection) ?? DirectionOf(result);
        var swingingMore = ClearConclusion(result, SignalIdDictionary.Steadiness) == SignalConclusion.SwingingMore;

        return projected == smoothed && !swingingMore && StoodOutWithin(result, RecentMonths).Count == 0
            ? Course.Continuing
            : Course.NotContinuing;
    }
}
