using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// Operations over the long run of a monthly series: where it stepped to a new level, and whether it has crept one way
/// within a stretch where the level held.
/// </summary>
/// <remarks>
/// Pure, like <see cref="SeriesAnalysis"/>: data in and data out, so a report can draw what a signal concluded.
/// <para>
/// These answer a different question from <see cref="SeriesAnalysis.JudgeDirection"/>. A direction asks how far a figure
/// moved against how much it usually swings, so a creep smaller than the swing reads as flat however long it runs. A card
/// gaining £30 a month against a £500 swing never clears the line at any horizon direction reaches. Drift asks instead
/// whether the months consistently point one way, which a creep does and a wander does not.
/// </para>
/// <para>
/// <b>A trend cannot be measured across a change of level.</b> A figure that sat at one level for three years and a
/// higher one since has every earlier month below every later one, which reads as the strongest creep there is even
/// where neither stretch crept at all. Taking the step out first and measuring across it does not work either: whatever
/// is left of the step after subtracting it falls between two halves of the record, and every pair spanning it agrees,
/// so a few per cent of error in the step decides the answer. Measured that way a figure that genuinely stepped and then
/// held scored higher than one that stepped and then really crept.
/// </para>
/// <para>
/// So nothing is subtracted. The steps are found, the series is split at them, and the drift is read inside the most
/// recent stretch long enough to say anything about. That stretch is one settled level throughout, which is the only
/// place a trend means what it says.
/// </para>
/// </remarks>
public static class DriftAnalysis
{
    /// <summary>How many months either side of a candidate month a step is measured across.</summary>
    public const int StepWindowMonths = 6;

    /// <summary>
    /// How many months a level is allowed to take to move, which are left out of the comparison either side of it.
    /// </summary>
    /// <remarks>
    /// A level rarely moves in one month. A change in how a card is used takes two or three, and those months belong to
    /// neither the old level nor the new one. Read into the window after the change they drag the measured step down
    /// towards nothing, so a real move can fail to clear its line by being gradual rather than by being small.
    /// </remarks>
    public const int StepSettleMonths = 3;

    /// <summary>
    /// How many times what the months either side of a step usually swing the step itself has to beat.
    /// </summary>
    public const decimal StepDeviations = 2;

    /// <summary>The most steps found in one series.</summary>
    public const int MostSteps = 2;

    /// <summary>
    /// The least of a figure's usual swing that the swing measured around a step may stand in for.
    /// </summary>
    /// <remarks>
    /// Half. Without a floor an unusually quiet stretch sets a line near nothing and every small move reads as a change
    /// of level; with the floor too low, ordinary noise produced steps of nearly two thousand pounds in a figure that
    /// never went anywhere.
    /// </remarks>
    public const decimal LocalSwingFloor = 0.5m;

    /// <summary>
    /// How much of what the series usually swings two months have to differ by before one counts as above the other.
    /// </summary>
    /// <remarks>
    /// Small, deliberately. Its only job is to stop trivial differences counting; whether the agreement means anything is
    /// what the score answers. Noise cannot fake a score, since it splits either way in equal measure and the two
    /// subtract.
    /// </remarks>
    public const decimal LevelMargin = 0.25m;

    private const int MonthsInYear = 12;

    /// <summary>
    /// The largest step in the series, or null where none beat its line.
    /// </summary>
    /// <param name="series">The months to search.</param>
    /// <param name="swing">How much the series usually moves from month to month, which floors the line.</param>
    /// <param name="apartFrom">Months already taken as steps, which no further step may sit alongside.</param>
    /// <remarks>
    /// Every month with a settled window either side is a candidate, so a step is dated to the month it happened rather
    /// than to wherever a fixed grid of blocks happened to fall. The month returned is where the level <b>started</b> to
    /// move, and the <see cref="StepSettleMonths"/> months after it are skipped.
    /// </remarks>
    public static LevelStep? FindStep(MonthlySeries series, decimal swing, IReadOnlyList<DateTime>? apartFrom = null)
    {
        var months = series.Months.ToList();
        if (months.Count < StepWindowMonths * 2 + StepSettleMonths)
            return null;

        LevelStep? largest = null;

        for (var at = StepWindowMonths; at + StepSettleMonths + StepWindowMonths <= months.Count; at++)
        {
            // Never alongside a step already found: its own windows would read across that change and see it again
            if (apartFrom is not null && apartFrom.Any(taken =>
                    Math.Abs(MonthsBetween(taken, months[at])) < StepWindowMonths + StepSettleMonths))
                continue;

            var before = Average(series, months, at - StepWindowMonths, StepWindowMonths);
            var after = Average(series, months, at + StepSettleMonths, StepWindowMonths);
            var change = after - before;

            if (Math.Abs(change) <= SwingAround(series, months, at, swing) * StepDeviations)
                continue;

            if (largest is null || Math.Abs(change) > Math.Abs(largest.Change))
                largest = new LevelStep(months[at], change, before, after);
        }

        return largest;
    }

    /// <summary>The steps in a series, largest first, at most <see cref="MostSteps"/> and never alongside each other.</summary>
    public static IReadOnlyList<LevelStep> FindSteps(MonthlySeries series, decimal swing)
    {
        var steps = new List<LevelStep>();
        var taken = new List<DateTime>();

        for (var found = 0; found < MostSteps; found++)
        {
            // Always the series as recorded, so every step is real money rather than what was left after a subtraction
            if (FindStep(series, swing, taken) is not { } step)
                break;

            steps.Add(step);
            taken.Add(step.Month);
        }

        return steps.AsReadOnly();
    }

    /// <summary>
    /// The months since the level last moved, which is the stretch a long run reading describes. Empty where the level
    /// moved too recently for there to be one.
    /// </summary>
    /// <param name="months">Every month in range, oldest first.</param>
    /// <param name="steps">The steps splitting it.</param>
    /// <param name="leastMonths">The fewest months needed before the stretch is worth reading at all.</param>
    /// <remarks>
    /// <b>Always the stretch running up to now, never an earlier one.</b> A question about where something has been
    /// heading is a question about the era it is in, so an older stretch is no answer to it however long it ran. Picking
    /// the longest instead had a five year card describing 2021 to 2023 because two changes of level had left nothing
    /// recent that was long enough.
    /// <para>
    /// Where that stretch is too short, nothing is returned rather than something else being read in its place. Falling
    /// back to the whole range would read straight back across the change of level, which is the one thing a trend
    /// cannot be measured across. A level that moved a year ago means there is no long run yet, and saying so is the
    /// honest answer.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<DateTime> SettledStretch(IReadOnlyList<DateTime> months,
        IEnumerable<LevelStep> steps, int leastMonths)
    {
        var start = 0;

        foreach (var step in steps.OrderBy(s => s.Month))
            for (var i = 0; i < months.Count; i++)
                if (months[i] == step.Month)
                {
                    start = Math.Max(start, Math.Min(i + StepSettleMonths, months.Count));
                    break;
                }

        return months.Count - start < leastMonths
            ? []
            : months.Skip(start).ToList().AsReadOnly();
    }

    /// <summary>
    /// How consistently a series points one way: every month set against every earlier month.
    /// </summary>
    /// <param name="series">The months to read, usually a rolling average so the pay cycle is smoothed out first.</param>
    /// <param name="swing">How much the series usually moves from month to month, which sets the margin.</param>
    /// <param name="comparable">
    /// Whether two months may be set against each other, which is how months tracking different accounts are kept apart.
    /// Every pair counts where not given.
    /// </param>
    /// <remarks>
    /// A pair counts as up or down only past <see cref="LevelMargin"/> of the usual swing, and every pair counts towards
    /// the total whether or not it was decisive. Dividing by the decisive pairs alone would call a flat figure with two
    /// chance pairs among forty-three level ones a perfect creep.
    /// </remarks>
    public static DriftAgreement Agreement(MonthlySeries series, decimal swing,
        Func<DateTime, DateTime, bool>? comparable = null)
    {
        var margin = swing * LevelMargin;
        var points = series.Values.ToList();

        var up = 0;
        var down = 0;
        var pairs = 0;

        for (var earlier = 0; earlier < points.Count; earlier++)
        for (var later = earlier + 1; later < points.Count; later++)
        {
            if (comparable is not null && !comparable(points[earlier].Key, points[later].Key))
                continue;

            pairs++;
            var change = points[later].Value - points[earlier].Value;

            if (change > margin)
                up++;
            else if (change < -margin)
                down++;
        }

        return new DriftAgreement(up, down, pairs);
    }

    /// <summary>
    /// How fast a series is creeping, in the figure's own units a year: the median of every pair's slope.
    /// </summary>
    /// <remarks>
    /// The median rather than a fitted line, so one exceptional stretch cannot set the pace, and it agrees with the
    /// agreement above because both read the same pairs. Null where no pair could be read.
    /// </remarks>
    public static decimal? SlopeAYear(MonthlySeries series, Func<DateTime, DateTime, bool>? comparable = null)
    {
        var points = series.Values.ToList();
        var slopes = new List<decimal>();

        for (var earlier = 0; earlier < points.Count; earlier++)
        for (var later = earlier + 1; later < points.Count; later++)
        {
            if (comparable is not null && !comparable(points[earlier].Key, points[later].Key))
                continue;

            var months = MonthsBetween(points[earlier].Key, points[later].Key);
            if (months == 0)
                continue;

            slopes.Add((points[later].Value - points[earlier].Value) / months * MonthsInYear);
        }

        if (slopes.Count == 0)
            return null;

        slopes.Sort();
        var middle = slopes.Count / 2;

        return slopes.Count % 2 == 1 ? slopes[middle] : (slopes[middle - 1] + slopes[middle]) / 2;
    }

    /// <summary>
    /// The months whose window counts one settled set of accounts throughout, so an average is never part of one set and
    /// part of another.
    /// </summary>
    /// <param name="window">How many months each average covers, the month itself included.</param>
    /// <remarks>
    /// A month's average reaches back across the window, so an account starting anywhere inside it mixes months counting
    /// that account with months that could not. Those averages sit between two levels and belong to neither, so they are
    /// left out rather than compared. <see cref="SameAccounts"/> then keeps apart the clean averages either side.
    /// </remarks>
    public static IEnumerable<DateTime> SettledMonths(IEnumerable<DateTime> months,
        IEnumerable<PositionAccount> accounts, int window)
    {
        var starts = accounts
            .Select(a => a.Snapshots.FirstMonth)
            .OfType<DateTime>()
            .ToList();

        return months.Where(month => !starts.Any(start => start > month.AddMonths(1 - window) && start <= month));
    }

    /// <summary>
    /// Whether two months counted the same accounts, so that setting them against each other measures the figure rather
    /// than which accounts were being tracked.
    /// </summary>
    /// <remarks>
    /// A total counts an account from its first recorded snapshot, so a total steps up wherever one starts. Across five
    /// years that step would agree with every pair spanning it, and the reading would look strongest about the thing that
    /// never happened. Pairs either side of an account starting are therefore left out rather than measured.
    /// </remarks>
    public static Func<DateTime, DateTime, bool> SameAccounts(IEnumerable<PositionAccount> accounts)
    {
        var starts = accounts
            .Select(a => a.Snapshots.FirstMonth)
            .OfType<DateTime>()
            .ToList();

        return (earlier, later) => !starts.Any(start => start > earlier && start <= later);
    }

    /// <summary>
    /// How much a figure was swinging around a candidate month: the spread of the movements within the settled months
    /// either side, never crossing the change itself.
    /// </summary>
    /// <remarks>
    /// <b>Measured where the step was, not over the last year.</b> A figure whose level moved years ago is often livelier
    /// now than it was then, precisely because of the move: a card used for the occasional thing swings by tens, and the
    /// same card used for everything swings by hundreds. Judging the change against the swing of the regime it produced
    /// sets the bar with the very thing it is meant to catch.
    /// </remarks>
    private static decimal SwingAround(MonthlySeries series, IReadOnlyList<DateTime> months, int at, decimal swing)
    {
        var changes = new List<decimal>();

        void MovementsWithin(int from)
        {
            for (var i = from + 1; i < from + StepWindowMonths; i++)
                if (series.TryGetValue(months[i], out var later) && series.TryGetValue(months[i - 1], out var earlier))
                    changes.Add(later - earlier);
        }

        MovementsWithin(at - StepWindowMonths);
        MovementsWithin(at + StepSettleMonths);

        return SeriesAnalysis.SampleStandardDeviation(changes) is { } local
            ? Math.Max(local, swing * LocalSwingFloor)
            : swing;
    }

    // The average of a run of the series' recorded months. Counted in recorded months rather than calendar months, so a
    // gap makes the run reach further back rather than leaving the window short of figures to average
    private static decimal Average(MonthlySeries series, IReadOnlyList<DateTime> months, int from, int count)
    {
        var total = 0m;
        for (var i = from; i < from + count; i++)
            if (series.TryGetValue(months[i], out var value))
                total += value;

        return total / count;
    }

    private static int MonthsBetween(DateTime first, DateTime last)
        => (last.Year - first.Year) * MonthsInYear + last.Month - first.Month;
}
