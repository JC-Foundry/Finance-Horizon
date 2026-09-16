using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Am I on course to improve over the next year? Whether the projection agrees with what the recent past says.
/// </summary>
/// <remarks>
/// Reads every account type, with recurring payments alongside. The projection a year ahead is read on its own rather
/// than voting, so it can be set against the direction the recent past votes for: an improvement is on course where the
/// two agree, and not yet backed where only the projection points to it.
/// </remarks>
public class OnCourseToImproveQuestion : VerdictQuestion
{
    // The projection read a year ahead, or six months where a year could not be read clearly
    private static readonly int[] ProjectionHorizons = [12, 6];

    private enum Course
    {
        Unclear,
        Holding,
        Improving,
        ImprovingUnbacked,
        Worsening
    }

    private static readonly IReadOnlyList<string> AccountVotes =
    [
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.Direction
    ];

    private static readonly IReadOnlyList<string> AccountCaveats =
    [
        SignalIdDictionary.ProjectedDirection,
        SignalIdDictionary.Steadiness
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

    private static readonly VerdictReading OnCourse = new("on-course", "On course to improve",
        "You look on course to improve over the next year.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading OnCourseCommitmentsRising = new("on-course-commitments-rising",
        "On course, commitments rising",
        "You look on course to improve over the next year, though your recurring payments are creeping up.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading PartlyOnCourse = new("partly-on-course", "Partly on course",
        "Some of your finances look on course to improve over the next year, and some do not.");

    private static readonly VerdictReading NotBackedYet = new("improvement-not-backed", "Improvement not backed yet",
        "The projection points to improvement over the next year, but your recent months do not back it up yet.");

    private static readonly VerdictReading NotOnCourse = new("not-on-course", "Not on course",
        "You do not look on course to improve over the next year.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading HoldingSteady = new("holding-steady-ahead", "Holding steady",
        "You look set to hold steady over the next year rather than improve.");

    public OnCourseToImproveQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.OnCourseToImprove,
        "Am I on course to improve over the next year?",
        "Whether the projection agrees with what the recent past says.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } =
        [Savings, CurrentAccounts, Cards, Commitments];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var courses = Present(results).Where(r => r.Dimension != Commitments).Select(CourseOf).ToList();

        var improving = courses.Contains(Course.Improving);
        var worsening = courses.Contains(Course.Worsening);

        if (improving && worsening)
            return PartlyOnCourse;

        if (improving)
            return results[Commitments].Outcome == DimensionOutcome.Rising ? OnCourseCommitmentsRising : OnCourse;

        if (worsening)
            return NotOnCourse;

        if (courses.Contains(Course.ImprovingUnbacked))
            return NotBackedYet;

        return courses.All(c => c == Course.Holding) ? HoldingSteady : null;
    }

    private static Course CourseOf(DimensionResult result)
    {
        if (ClearDirection(result, SignalIdDictionary.ProjectedDirection, ProjectionHorizons) is not { } projected)
            return Course.Unclear;

        var agreesWithThePast = projected == DirectionOf(result);

        if (IsImprovement(result, projected))
            return agreesWithThePast ? Course.Improving : Course.ImprovingUnbacked;

        if (IsWorsening(result, projected))
            return agreesWithThePast ? Course.Worsening : Course.Unclear;

        return Course.Holding;
    }
}
