using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether any of the horizon's months moved out of the ordinary for each type, judged as report 8c judges a type's total.
/// </summary>
/// <remarks>
/// Each month is set against the twelve before it, so a month can only be judged where enough of those moved. The same
/// stretch a year earlier is judged too, so a question can tell whether months standing out are becoming more or less
/// frequent. An unusual month may be perfectly genuine, so it is a caveat for a conclusion rather than a conclusion of its
/// own.
/// </remarks>
public class UnusualMonthsSignal : PositionSignal
{
    public UnusualMonthsSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.UnusualMonths,
        "Unusual months",
        "Months that moved well outside how much the months before them usually moved.",
        SignalKind.UnusualMonths,
        // A caveat on what other signals conclude rather than a direction of its own
        SignalWeight.None,
        SignalHorizons.Year)
    {
        ReportId = ReportIdDictionary.UnusualMovements
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;
        var horizon = context.HorizonMonths;
        var from = openWindow.AddMonths(1 - horizon);

        // Every month judged, now and a year earlier, and the year before each that it is judged against
        var spans = SeriesAnalysis.MonthlySpans(
            from.AddYears(-1).AddMonths(-SeriesAnalysis.WobbleBaselineMonths), openWindow);
        var movements = SeriesAnalysis.Movements(context.Total, spans);

        var evidence = EvidenceFor(context, (from.AddMonths(-1), openWindow));

        var judged = JudgedMonths(movements, from, openWindow);
        var length = Share(judged, horizon);

        if (judged == 0)
            return NotEnough(context, evidence, length, "Too few months have moved to know what usual looks like.");

        var unusual = SeriesAnalysis.FlagUnusual(movements, from, openWindow, SeriesAnalysis.UnusualDeviations);

        var earlierFrom = from.AddYears(-1);
        var earlierTo = openWindow.AddYears(-1);
        var earlierUnusual = JudgedMonths(movements, earlierFrom, earlierTo) == 0
            ? null
            : SeriesAnalysis.FlagUnusual(movements, earlierFrom, earlierTo, SeriesAnalysis.UnusualDeviations);

        // How far past the edge of usual the most unusual month went, full once it is as far past again. Nothing stood out
        // otherwise, which is not a line anything sits near.
        var clarity = unusual.Count == 0
            ? 1
            : unusual.Max(u =>
            {
                var halfWidth = (u.UsualHigh - u.UsualLow) / 2;
                var usual = (u.UsualHigh + u.UsualLow) / 2;
                return Math.Min(1, (Math.Abs(u.Movement.Change - usual) - halfWidth) / halfWidth);
            });

        var conclusion = unusual.Count == 0 ? SignalConclusion.NoUnusualMonths : SignalConclusion.SomeUnusualMonths;

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), clarity))
            with
            {
                FlaggedMonths = unusual.Select(FlaggedOf).ToList().AsReadOnly(),
                EarlierFlaggedMonths = earlierUnusual?.Select(FlaggedOf).ToList().AsReadOnly(),
                Details = unusual.Count == 0
                    ? ["Every month judged moved about as usual"]
                    : unusual
                        .Select(u => $"{u.Movement.Span.To.ToString(ReportTooltips.MonthFormat)}: " +
                                     $"{ReportTooltips.Signed(u.Movement.Change)}, usually between {u.UsualLow:C} and {u.UsualHigh:C}")
                        .ToList()
                        .AsReadOnly()
            };
    }

    // The months from the first to the last that could be judged: ones that moved, where enough of the twelve months
    // before them moved too
    private static int JudgedMonths(IReadOnlyList<Movement> movements, DateTime first, DateTime last)
        => movements.Count(m =>
            m.Span.To >= first && m.Span.To <= last
            && movements.Count(b => b.Span.To >= m.Span.To.AddMonths(-SeriesAnalysis.WobbleBaselineMonths)
                                    && b.Span.To < m.Span.To) >= SeriesAnalysis.MinimumWobbleMovements);

    private static FlaggedMonth FlaggedOf(UnusualMovement unusual)
        => new(unusual.Movement.Span.To, unusual.Movement.Change);
}
