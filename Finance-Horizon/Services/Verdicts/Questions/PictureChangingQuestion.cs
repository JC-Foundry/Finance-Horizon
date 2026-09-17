using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my financial picture genuinely changing? Whether where things stand now differs from the averages before.
/// </summary>
/// <remarks>
/// Reads every account type against its own previous averages. A type is changing where its recent months are clearly
/// above or below the stretch before them or the same months a year earlier, where it has turned recently, or where it
/// swings noticeably more or less than it did. It is not changing where the recent months sit within the usual swing of
/// the averages before them.
/// </remarks>
public class PictureChangingQuestion : VerdictQuestion
{
    // The recent stretches set against the averages before them, shortest first
    private static readonly int[] RecentHorizons = [VerdictAnalysis.RecentHorizonMonths, 6];

    private enum PictureChange
    {
        Unclear,
        NotChanging,
        Better,
        Worse,
        Changing
    }

    private static readonly IReadOnlyList<string> Caveats =
    [
        SignalIdDictionary.Steadiness,
        SignalIdDictionary.UnusualMonths
    ];

    // Framed by the most recent stretch the reading sets against the averages before. Left to its longest, the sentence
    // quoted a comparison reaching back three years on a question about where things stand now.
    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Caveats)
        with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = VerdictAnalysis.RecentHorizonMonths };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Caveats)
        with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = VerdictAnalysis.RecentHorizonMonths };

    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Caveats)
        with { Framing = DimensionFraming.AgainstPrevious, FramingMonths = VerdictAnalysis.RecentHorizonMonths };

    private static readonly VerdictReading ChangingForTheBetter = new("changing-for-the-better", "Changing for the better",
        "Your financial picture is genuinely changing, for the better.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading ChangingForTheWorse = new("changing-for-the-worse", "Changing for the worse",
        "Your financial picture is genuinely changing, for the worse.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading Changing = new("changing", "Changing",
        "Your financial picture is genuinely changing, though not all one way.");

    private static readonly VerdictReading NotChanging = new("not-changing", "Not changing",
        "Your financial picture is much as it has been.");

    public PictureChangingQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.PictureChanging,
        "Is my financial picture genuinely changing?",
        "Whether where things stand now differs from the averages before.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var changes = Present(results).Select(ChangeOf).ToList();

        var better = changes.Contains(PictureChange.Better);
        var worse = changes.Contains(PictureChange.Worse);
        var changing = changes.Contains(PictureChange.Changing);

        if (better && !worse && !changing)
            return ChangingForTheBetter;

        if (worse && !better && !changing)
            return ChangingForTheWorse;

        if (better || worse || changing)
            return Changing;

        return changes.All(c => c == PictureChange.NotChanging) ? NotChanging : null;
    }

    private static PictureChange ChangeOf(DimensionResult result)
    {
        var againstBefore = ClearDirection(result, SignalIdDictionary.PeriodComparison, RecentHorizons);
        var againstLastYear = ClearDirection(result, SignalIdDictionary.SameMonthsLastYear, RecentHorizons);

        TrendDirection?[] moves = [againstBefore, againstLastYear, result.RecentDirection];
        var better = moves.Any(d => IsImprovement(result, d));
        var worse = moves.Any(d => IsWorsening(result, d));

        if (better && worse)
            return PictureChange.Changing;

        if (better)
            return PictureChange.Better;

        if (worse)
            return PictureChange.Worse;

        // Swinging noticeably more or less is a change, though neither better nor worse on its own
        if (ClearConclusion(result, SignalIdDictionary.Steadiness) is SignalConclusion.SwingingMore
            or SignalConclusion.Steadier)
            return PictureChange.Changing;

        return againstBefore == TrendDirection.Flat || againstLastYear == TrendDirection.Flat
            ? PictureChange.NotChanging
            : PictureChange.Unclear;
    }
}
