using Finance_Horizon.Enums;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is this recent change a real trend or just a blip? Whether raw movement survives smoothing and is not carried by a month
/// that stood out.
/// </summary>
/// <remarks>
/// Reads every account type. A recent change is the raw direction over the last 3 or 6 months. It is a real trend where
/// the smoothed direction agrees, the months do not clearly go the other way, and no month in that stretch stood out;
/// otherwise it is a blip.
/// </remarks>
public class TrendOrBlipQuestion : VerdictQuestion
{
    // Long enough to smooth over, short enough to still be recent
    private const int RecentMonths = 6;

    private enum RecentChange
    {
        None,
        Trend,
        Blip
    }

    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.Direction,
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.MonthlyMovement
    ];

    private static readonly IReadOnlyList<string> Caveats =
    [
        SignalIdDictionary.Steadiness,
        SignalIdDictionary.UnusualMonths
    ];

    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Votes, Caveats)
        with { Framing = DimensionFraming.Persistence };

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes, Caveats)
        with { Framing = DimensionFraming.Persistence };

    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Votes, Caveats)
        with { Framing = DimensionFraming.Persistence };

    private static readonly VerdictReading RealTrend = new("real-trend", "Real trend",
        "The recent change looks like a real trend.");

    private static readonly VerdictReading Blip = new("blip", "Blip",
        "The recent change looks like a blip rather than a trend.");

    private static readonly VerdictReading TrendAndBlip = new("trend-and-blip", "Trend and blip",
        "Some of the recent change looks like a real trend, and some like a blip.");

    private static readonly VerdictReading NoRecentChange = new("no-recent-change", "No recent change",
        "Nothing has changed enough recently to call it a trend or a blip.");

    public TrendOrBlipQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.TrendOrBlip,
        "Is this recent change a real trend or just a blip?",
        "Whether raw movement survives smoothing and is not carried by a month that stood out.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var changes = Present(results).Select(ChangeOf).ToList();

        var trends = changes.Contains(RecentChange.Trend);
        var blips = changes.Contains(RecentChange.Blip);

        return (trends, blips) switch
        {
            (true, true) => TrendAndBlip,
            (true, false) => RealTrend,
            (false, true) => Blip,
            _ => NoRecentChange
        };
    }

    private static RecentChange ChangeOf(DimensionResult result)
    {
        var raw = ClearDirection(result, SignalIdDictionary.Direction, VerdictAnalysis.RecentHorizonMonths, RecentMonths);
        if (raw is null or TrendDirection.Flat)
            return RecentChange.None;

        var survivesSmoothing = ClearDirection(result, SignalIdDictionary.SmoothedDirection, RecentMonths) == raw;
        var monthsGoOtherWay = ClearDirection(result, SignalIdDictionary.MonthlyMovement, RecentMonths) is { } months
                               && months != raw;
        var carriedByOneMonth = StoodOutWithin(result, RecentMonths).Count > 0;

        return survivesSmoothing && !monthsGoOtherWay && !carriedByOneMonth ? RecentChange.Trend : RecentChange.Blip;
    }
}
