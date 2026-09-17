using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// Operations over any monthly series, whatever it was read from.
/// </summary>
/// <remarks>
/// Pure, like <see cref="PositionAnalysis"/>: data in and data out, so the Dashboard can reuse what reports do.
/// </remarks>
public static class SeriesAnalysis
{
    /// <summary>How many months of movements normal wobble is measured over.</summary>
    public const int WobbleBaselineMonths = 12;

    /// <summary>The fewest movements normal wobble is measured from. Fewer say too little about what normal is.</summary>
    public const int MinimumWobbleMovements = 6;

    /// <summary>
    /// How many months a figure is smoothed over before its direction is judged, as the Dashboard verdict smooths it.
    /// </summary>
    public const int SmoothingMonths = 3;

    /// <summary>How many standard deviations from its usual movement a month has to be to stand out.</summary>
    public const decimal UnusualDeviations = 2;

    /// <summary>
    /// How many standard deviations of its monthly movements, widened by the square root of the months, a figure has to
    /// move across a stretch to be heading anywhere.
    /// </summary>
    /// <remarks>
    /// Half rather than one. At a whole standard deviation, cards owing £947 more across a year and £491 more across three
    /// months both read as steady, which is not what anyone looking at those figures would call them. The comparisons and
    /// unusual months keep their own lines: comparisons are already quick to call a difference, and an unusual month at one
    /// standard deviation would be one month in three.
    /// </remarks>
    public const decimal DirectionDeviations = 0.5m;

    /// <summary>
    /// A series' values at a range's readings. A reading with nothing recorded is left out.
    /// </summary>
    public static MonthlySeries AtReadings(MonthlySeries series, IEnumerable<DateTime> readings)
    {
        var sampled = new List<KeyValuePair<DateTime, decimal>>();
        foreach (var reading in readings)
            if (series.TryGetValue(reading, out var value))
                sampled.Add(new KeyValuePair<DateTime, decimal>(reading, value));

        return new MonthlySeries(sampled);
    }

    /// <summary>
    /// Spans of one month each, ending at every month from <paramref name="firstEnd"/> to <paramref name="lastEnd"/>.
    /// </summary>
    public static IReadOnlyList<ReportSpan> MonthlySpans(DateTime firstEnd, DateTime lastEnd)
    {
        var spans = new List<ReportSpan>();
        for (var month = new DateTime(firstEnd.Year, firstEnd.Month, 1); month <= lastEnd; month = month.AddMonths(1))
            spans.Add(new ReportSpan(month.AddMonths(-1), month));

        return spans.AsReadOnly();
    }

    /// <summary>
    /// How far the series moved across each span, from its value at the span's start to its value at the end.
    /// </summary>
    /// <remarks>
    /// A span with nothing at either end has no movement, rather than one measured from zero or from an earlier month:
    /// a column labelled June never holds the change from April.
    /// </remarks>
    public static IReadOnlyList<Movement> Movements(MonthlySeries series, IEnumerable<ReportSpan> spans)
    {
        var movements = new List<Movement>();
        foreach (var span in spans)
            if (series.TryGetValue(span.From, out var from) && series.TryGetValue(span.To, out var to))
                movements.Add(new Movement(span, from, to));

        return movements.AsReadOnly();
    }

    /// <summary>
    /// The average of each window of months ending at the months asked for.
    /// </summary>
    /// <param name="windowMonths">How many months each window holds, the month itself included.</param>
    /// <param name="at">The months to average at. A window can reach back before the first of them.</param>
    /// <remarks>
    /// A window averages whatever months within it hold a figure, as totals add up what was recorded. A month is only
    /// left out where nothing in its window was recorded.
    /// </remarks>
    public static RollingAverage RollingMean(MonthlySeries series, int windowMonths, IEnumerable<DateTime> at)
    {
        if (windowMonths < 1)
            throw new ArgumentOutOfRangeException(nameof(windowMonths), "A window holds at least one month.");

        var averages = new List<KeyValuePair<DateTime, decimal>>();
        var monthsAveraged = new Dictionary<DateTime, int>();

        foreach (var month in at)
        {
            var values = new List<decimal>();
            for (var back = 0; back < windowMonths; back++)
                if (series.TryGetValue(month.AddMonths(-back), out var value))
                    values.Add(value);

            if (values.Count == 0)
                continue;

            averages.Add(new KeyValuePair<DateTime, decimal>(month, values.Average()));
            monthsAveraged[month] = values.Count;
        }

        return new RollingAverage(new MonthlySeries(averages), monthsAveraged.AsReadOnly());
    }

    /// <summary>
    /// The series moved forward by whole years, so an earlier year's months sit over this year's.
    /// </summary>
    public static MonthlySeries ShiftYears(MonthlySeries series, int years)
        => new(series.Values.Select(v => new KeyValuePair<DateTime, decimal>(v.Key.AddYears(years), v.Value)));

    /// <summary>
    /// How much a figure normally wobbles: the standard deviation of its movements. Null where there are too few to say.
    /// </summary>
    /// <remarks>
    /// Of the movements, not the values: a total climbing steadily has values spread far apart purely because it is
    /// climbing, and measuring against them would call a strong trend flat. The sample standard deviation, since a year
    /// of movements is a sample of how a figure behaves rather than all of it.
    /// </remarks>
    public static decimal? Wobble(IReadOnlyCollection<Movement> movements)
        => movements.Count < MinimumWobbleMovements
            ? null
            : SampleStandardDeviation(movements.Select(m => m.Change).ToList());

    /// <summary>
    /// The sample standard deviation of some figures, or null where there are fewer than the two it needs.
    /// </summary>
    public static decimal? SampleStandardDeviation(IReadOnlyCollection<decimal> values)
    {
        if (values.Count < 2)
            return null;

        var doubles = values.Select(v => (double)v).ToList();
        var mean = doubles.Average();
        var variance = doubles.Sum(d => (d - mean) * (d - mean)) / (doubles.Count - 1);

        return (decimal)Math.Sqrt(variance);
    }

    /// <summary>
    /// How much some movements usually spread, leaving out the months named as having stood out. Null where there are
    /// fewer than two movements altogether.
    /// </summary>
    /// <param name="stoodOut">The months to leave out, as <see cref="FlagUnusual"/> names them.</param>
    /// <remarks>
    /// One exceptional month, such as a December bonus, widens an ordinary standard deviation across every month it sits
    /// among, until real movement reads as ordinary. Leaving it out says how much things usually move.
    /// <para>
    /// The months are named by the caller rather than found here, so that whatever a verdict tells someone stood out is
    /// exactly what its usual swing left out. Measuring the outliers again by a rule of its own gave two different
    /// answers on the same card.
    /// </para>
    /// <para>
    /// Where leaving them out would leave fewer than two movements, the ordinary spread is kept. For verdicts only: the
    /// reports and the Dashboard's trend tiles measure the ordinary spread.
    /// </para>
    /// </remarks>
    public static decimal? SpreadWithout(IReadOnlyCollection<Movement> movements, IReadOnlySet<DateTime> stoodOut)
    {
        var all = movements.Select(m => m.Change).ToList();
        var kept = movements.Where(m => !stoodOut.Contains(m.Span.To)).Select(m => m.Change).ToList();

        return kept.Count < 2 ? SampleStandardDeviation(all) : SampleStandardDeviation(kept);
    }

    /// <summary>
    /// How much a figure usually wobbles, leaving out the months that stood out. Null where there are too few to say.
    /// </summary>
    /// <remarks>As <see cref="Wobble"/>, measured by <see cref="SpreadWithout"/>. For verdicts only.</remarks>
    public static decimal? WobbleWithout(IReadOnlyCollection<Movement> movements, IReadOnlySet<DateTime> stoodOut)
        => movements.Count < MinimumWobbleMovements ? null : SpreadWithout(movements, stoodOut);

    /// <summary>
    /// How far a figure has to move across a stretch of months before it has actually gone anywhere:
    /// <see cref="DirectionDeviations"/> of its usual monthly swing, widened by the square root of the months.
    /// </summary>
    /// <remarks>
    /// Wobble builds up with the square root of the months rather than in step with them, which is how a projection's
    /// band widens. Setting an average monthly movement against a single month's swing asks instead for the whole move
    /// to beat that swing once for every month in the window, so the bar rises the longer the window and a real drift
    /// can never be called anything but flat. A savings total swinging by £565 a month would have had to move £6,787
    /// across a year before it counted as heading anywhere.
    /// </remarks>
    public static decimal DirectionLine(decimal wobble, int months)
        => wobble * DirectionDeviations * (months <= 1 ? 1 : (decimal)Math.Sqrt(months));

    /// <summary>
    /// Whether a figure is rising, flat or falling as at a month, or null where there is too little history to say.
    /// </summary>
    /// <param name="movements">
    /// The figure's monthly movements, reaching back at least <see cref="WobbleBaselineMonths"/> to <paramref name="asAt"/>.
    /// </param>
    /// <param name="windowMonths">How many months up to and including <paramref name="asAt"/> direction is judged over.</param>
    /// <param name="wobbleOf">
    /// How the usual wobble is measured from the last twelve months' movements, where not <see cref="Wobble"/>.
    /// </param>
    /// <remarks>
    /// Rising or falling only where the figure moved further across the window than <see cref="DirectionLine"/> allows
    /// for; otherwise flat. A steady saver reads as rising and a current account swinging with the pay cycle reads as
    /// flat, without a threshold set by hand for either.
    /// </remarks>
    public static DirectionJudgement? JudgeDirection(IReadOnlyList<Movement> movements, DateTime asAt, int windowMonths,
        Func<IReadOnlyCollection<Movement>, decimal?>? wobbleOf = null)
    {
        var baseline = EndingBetween(movements, asAt.AddMonths(1 - WobbleBaselineMonths), asAt);
        var window = EndingBetween(movements, asAt.AddMonths(1 - windowMonths), asAt);
        Func<IReadOnlyCollection<Movement>, decimal?> measure = wobbleOf ?? Wobble;

        if (window.Count == 0 || measure(baseline) is not { } wobble)
            return null;

        // The whole move across the window, against what the months could have wobbled to on their own
        var change = window.Sum(m => m.Change);
        var line = DirectionLine(wobble, window.Count);

        var direction = Math.Abs(change) <= line ? TrendDirection.Flat
            : change > 0 ? TrendDirection.Rising
            : TrendDirection.Falling;

        return new DirectionJudgement(direction, change, window.Count);
    }

    /// <summary>
    /// The movements ending from <paramref name="from"/> to <paramref name="to"/> that stood out, newest first, each with
    /// the range a movement would usually fall within.
    /// </summary>
    /// <param name="movements">
    /// Monthly movements, reaching back at least <see cref="WobbleBaselineMonths"/> before <paramref name="from"/>.
    /// </param>
    /// <param name="deviations">How many standard deviations from its usual movement a month has to be.</param>
    /// <remarks>
    /// Each month is set against the twelve months before it, not including itself, so a spike never widens the wobble
    /// it is measured against. Usual is the average movement over those months, so a steady saver's usual rise is not
    /// itself unusual.
    /// <para>
    /// A figure that never moved over those months has no wobble to measure against, so nothing is flagged for it.
    /// Otherwise an untouched account would be flagged for its first penny of interest.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<UnusualMovement> FlagUnusual(IReadOnlyList<Movement> movements, DateTime from,
        DateTime to, decimal deviations)
    {
        var unusual = new List<UnusualMovement>();

        foreach (var movement in EndingBetween(movements, from, to))
        {
            var month = movement.Span.To;
            var baseline = EndingBetween(movements, month.AddMonths(-WobbleBaselineMonths), month.AddMonths(-1));

            if (Wobble(baseline) is not { } wobble || wobble == 0)
                continue;

            var usual = baseline.Average(m => m.Change);
            var spread = wobble * deviations;

            if (Math.Abs(movement.Change - usual) > spread)
                unusual.Add(new UnusualMovement(movement, usual - spread, usual + spread));
        }

        return unusual
            .OrderByDescending(u => u.Movement.Span.To)
            .ToList()
            .AsReadOnly();
    }

    // The movements whose span ends in a month from the first given to the last, both included
    private static List<Movement> EndingBetween(IEnumerable<Movement> movements, DateTime firstEnd, DateTime lastEnd)
        => movements.Where(m => m.Span.To >= firstEnd && m.Span.To <= lastEnd).ToList();
}
