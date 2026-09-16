using Finance_Horizon.Enums;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my financial momentum improving or weakening? Whether the rate and direction of change is itself getting better or
/// worse.
/// </summary>
/// <remarks>
/// Reads every account type, setting the last 3 months against the last 12. Momentum turns where the recent direction is
/// better or worse news than the longer one. Heading the same way, it picks up where a month's movement is more than half
/// as much again as over the year, and eases off where it is under two thirds as much, which is good news only where that
/// way is.
/// </remarks>
public class MomentumQuestion : VerdictQuestion
{
    // The longer pace momentum is set against
    private const int LongerMonths = 12;

    // How many times faster a pace has to be than the other to count as picking up, or slower to count as easing off
    private const decimal PaceRatio = 1.5m;

    private enum Momentum
    {
        Steady,
        Improving,
        Weakening
    }

    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.MonthlyMovement,
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.Direction,
        SignalIdDictionary.ProjectedDirection
    ];

    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.Pace };
    private static readonly VerdictDimension CurrentAccounts = QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.Pace };
    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.Pace };

    private static readonly VerdictReading Improving = new("momentum-improving", "Gaining momentum",
        "Your financial momentum is improving.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading Weakening = new("momentum-weakening", "Losing momentum",
        "Your financial momentum is weakening.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading ImprovingAndWeakening = new("momentum-mixed", "Gaining and losing momentum",
        "Your momentum is improving in some ways and weakening in others.");

    private static readonly VerdictReading Steady = new("momentum-steady", "Steady momentum",
        "Your financial momentum is holding steady.");

    public MomentumQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.Momentum,
        "Is my financial momentum improving or weakening?",
        "Whether the rate and direction of change is itself getting better or worse.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var momentum = Present(results).Select(MomentumOf).ToList();

        return (momentum.Contains(Momentum.Improving), momentum.Contains(Momentum.Weakening)) switch
        {
            (true, true) => ImprovingAndWeakening,
            (true, false) => Improving,
            (false, true) => Weakening,
            _ => Steady
        };
    }

    private static Momentum MomentumOf(DimensionResult result)
    {
        var recentDirection = ClearDirection(result, SignalIdDictionary.Direction, VerdictAnalysis.RecentHorizonMonths)
                              ?? result.RecentDirection;
        var longerDirection = ClearDirection(result, SignalIdDictionary.Direction, LongerMonths) ?? DirectionOf(result);

        if (recentDirection is not { } recent || longerDirection is not { } longer)
            return Momentum.Steady;

        // A turn to better or worse news is a change of momentum in itself
        var turn = Rank(result, recent) - Rank(result, longer);
        if (turn != 0)
            return turn > 0 ? Momentum.Improving : Momentum.Weakening;

        // Heading the same way: whether the pace has picked up or eased off
        if (recent == TrendDirection.Flat
            || CountedFinding(result, SignalIdDictionary.Direction, VerdictAnalysis.RecentHorizonMonths)?.Change is not
                { } recentPace
            || CountedFinding(result, SignalIdDictionary.Direction, LongerMonths)?.Change is not { } longerPace)
            return Momentum.Steady;

        var pickedUp = Math.Abs(recentPace.Amount) > Math.Abs(longerPace.Amount) * PaceRatio;
        var easedOff = Math.Abs(recentPace.Amount) * PaceRatio < Math.Abs(longerPace.Amount);
        var goodWay = IsImprovement(result, recent);

        return (pickedUp, easedOff) switch
        {
            (true, _) => goodWay ? Momentum.Improving : Momentum.Weakening,
            (_, true) => goodWay ? Momentum.Weakening : Momentum.Improving,
            _ => Momentum.Steady
        };
    }

    // Worse news, holding, or better news for the dimension
    private static int Rank(DimensionResult result, TrendDirection direction)
        => IsImprovement(result, direction) ? 1 : IsWorsening(result, direction) ? -1 : 0;
}
