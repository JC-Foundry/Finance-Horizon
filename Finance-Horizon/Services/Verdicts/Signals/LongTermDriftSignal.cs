using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// Whether each type has crept one way across the last five years, however small each month's move.
/// </summary>
/// <remarks>
/// The direction signals cannot see this. A direction asks how far a figure moved against how much it usually swings, so
/// a card gaining £30 a month against a £500 swing never clears the line at any horizon they reach, year after year. This
/// asks instead whether the months consistently point one way: every month against every earlier month, counting how
/// many rose and how many fell. A creep agrees with itself; a wander does not.
/// <para>
/// A step is taken out first, or the two could not be told apart: a figure that sits at one level and then a higher one
/// has every earlier month below every later one, which is the strongest possible reading of a creep that never happened.
/// What was taken out is said, and the sharp change signal reports it in its own right.
/// </para>
/// <para>
/// Read through a rolling average rather than the total as recorded, so the pay cycle is smoothed away before the months
/// are set against one another. That smoothing is also why the line is set high: a heavily smoothed figure wanders in
/// long slow curves that agree with themselves over a stretch even with nothing behind them.
/// </para>
/// </remarks>
public class LongTermDriftSignal : PositionSignal
{
    private const int MonthsInYear = 12;

    /// <summary>How many years back the drift is read over.</summary>
    private const int YearsRead = 5;

    /// <summary>How far one way the pairs have to point before the figure counts as drifting.</summary>
    /// <remarks>
    /// One line for both windows. It was set higher for the wider window at first, on the reasoning that the more an
    /// average smooths the more a wander survives it as a smooth curve; that is the wrong way round, and only made the
    /// two windows disagree about the same figure.
    /// <para>
    /// Checked against six shapes with known answers: a figure that stepped and then crept, one that stepped and then
    /// held, a spike and a return, ordinary noise, and steady creeps up and down. Those that crept scored 0.62 to 0.76
    /// and those that did not scored 0.10 to 0.19, so the line sits between them with room either side.
    /// </para>
    /// </remarks>
    private const decimal DriftLine = 0.40m;

    /// <summary>
    /// The fewest settled months a long run can be read over.
    /// </summary>
    /// <remarks>
    /// A year. Long enough that a season cannot pass for a trend, short enough that a level which moved eighteen months
    /// ago still leaves something to read. It was two years, which on six years of records still answered that there was
    /// nothing to say about two of the three types, because each had moved level within that time.
    /// </remarks>
    private const int MinimumMonths = 12;

    public LongTermDriftSignal(PositionsCache positions)
        : base(positions)
    {
    }

    public override SignalDefinition Definition { get; } = new(
        SignalIdDictionary.LongTermDrift,
        "Long-term drift",
        "Whether the years consistently point one way, however small each month's move.",
        SignalKind.Drift,
        // Reads every month of five years, but through an average and as agreement rather than as an amount
        SignalWeight.Medium,
        SignalHorizons.Windows)
    {
        ReportId = ReportIdDictionary.RollingAverage
    };

    protected override SignalFinding MeasureFor(PositionSignalContext context)
    {
        var openWindow = context.OpenWindow;

        // The horizon is the window the long run is read through, never how far back it looks
        var window = context.HorizonMonths;
        var first = openWindow.AddMonths(1 - YearsRead * MonthsInYear);

        var evidence = EvidenceFor(context, (first, openWindow));

        // Only the years being read, so a step further back than the window cannot be found and taken out of it
        var read = SeriesAnalysis.AtReadings(context.Total, MonthsFrom(first, openWindow));
        var recorded = read.Values.Count();
        var length = Share(recorded, YearsRead * MonthsInYear);

        if (recorded < MinimumMonths)
            return NotEnough(context, evidence, length,
                $"Only {recorded} months are recorded, which is too few to read a long run over");

        var movements = UsualMovements(context);
        if (SeriesAnalysis.WobbleWithout(movements, context.StoodOut) is not { } swing)
            return NotEnough(context, evidence, length,
                "Too few months have moved to tell a creep from the usual swing.");

        // A trend cannot be read across a change of level, and taking the step out instead leaves whatever is left of it
        // sitting between two halves of the record, where every pair spanning it agrees. So the series is split at its
        // steps and the most recent settled stretch is what gets read.
        var steps = DriftAnalysis.FindSteps(read, swing);
        var inRange = MonthsFrom(first, openWindow).ToList();
        var stretch = DriftAnalysis.SettledStretch(inRange, steps, MinimumMonths);

        // The level moved too recently for there to be a long run yet. Reading back across the change instead would
        // report the change itself as a creep, which is the one thing this signal exists not to do.
        if (stretch.Count == 0)
            return NotEnough(context, evidence, length,
                $"The level moved as recently as {steps.Max(s => s.Month).ToString(ReportTooltips.MonthFormat)}, " +
                $"so fewer than {MinimumMonths} months have settled since, which is too few to read a long run over");

        // An average reaching across an account starting belongs to neither the set before it nor the set after, so it
        // is left out
        var months = DriftAnalysis.SettledMonths(stretch, context.Accounts, window).ToList();
        var averaged = SeriesAnalysis.RollingMean(read, window, months).Averages;

        var comparable = DriftAnalysis.SameAccounts(context.Accounts);
        var agreement = DriftAnalysis.Agreement(averaged, swing, comparable);

        if (agreement.Pairs == 0)
            return NotEnough(context, evidence, length,
                "No two months could be set against each other with the same accounts counted in both.");

        var line = DriftLine;
        var score = agreement.Score;

        var conclusion = Math.Abs(score) <= line ? SignalConclusion.NoDrift
            : score > 0 ? SignalConclusion.DriftingUp
            : SignalConclusion.DriftingDown;

        var slope = DriftAnalysis.SlopeAYear(averaged, comparable);

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context),
                    ClarityAgainstLine(score, line)))
            with
            {
                Change = slope is null ? null : new SignalChange(slope.Value, SignalChangeUnit.PerYear),
                Details = LinesFor(agreement, slope, window, stretch, inRange),
                Context = UsualSwingLine(swing)
            };
    }

    private static IReadOnlyList<string> LinesFor(DriftAgreement agreement, decimal? slope, int window,
        IReadOnlyList<DateTime> stretch, IReadOnlyList<DateTime> inRange)
    {
        var lines = new List<string>
        {
            slope is { } perYear && Math.Abs(perYear) >= 1
                ? $"Moved about {ReportTooltips.Signed(perYear)} a year, read through a {window} month average"
                : $"Moved barely anything a year, read through a {window} month average"
        };

        var agreed = Math.Max(agreement.Up, agreement.Down);
        var way = agreement.Up >= agreement.Down ? "above" : "below";
        lines.Add($"In {agreed} of {agreement.Pairs} comparisons a later month sat {way} an earlier one");

        // Which months were read, said whenever they are not all of them, so a reading can never quietly describe a
        // shorter stretch than the one it appears to be about
        if (stretch.Count > 0 && stretch.Count < inRange.Count)
            lines.Add($"Read over {stretch[0].ToString(ReportTooltips.MonthFormat)} to " +
                      $"{stretch[^1].ToString(ReportTooltips.MonthFormat)}, since the level moved before that and a " +
                      "creep cannot be read across a change of level");

        return lines.AsReadOnly();
    }
}
