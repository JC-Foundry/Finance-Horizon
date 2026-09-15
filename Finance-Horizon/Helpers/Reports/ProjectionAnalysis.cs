using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// Where a type's total is heading: the pace it has been moving at, shaped by how the same months moved in earlier years.
/// </summary>
/// <remarks>
/// Pure, like <see cref="SeriesAnalysis"/>. Movements are worked out for each account and then added up, never taken as
/// the difference between two totals as report 3 takes them. A total steps up where an account starts counting and dips
/// where a snapshot is missing, and the shape would repeat either one a year later. See docs/design/projections.md.
/// </remarks>
public static class ProjectionAnalysis
{
    /// <summary>How many months of history pace is measured over, for each month projected.</summary>
    public const int LookbackMonthsPerMonthAhead = 2;

    /// <summary>
    /// The furthest a projection reaches. Any further and a month's shape would come from a month not recorded yet.
    /// </summary>
    public const int MaximumHorizonMonths = 12;

    /// <summary>How many earlier years each month's shape is averaged over, where they are recorded.</summary>
    public const int ShapeYears = 3;

    /// <summary>The fewest months with anything recorded within the lookback that a projection is made from.</summary>
    public const int MinimumRecordedMonths = 6;

    /// <summary>
    /// The figure a projection starts from, or null where none of the accounts has been recorded yet.
    /// </summary>
    /// <remarks>
    /// Each account at its figure for the open window, or at its latest figure before it where the open window is not
    /// recorded yet, so a month part way through being recorded does not pull the whole projection down. An account
    /// counts from its first recorded snapshot, as it does in every total.
    /// </remarks>
    public static ProjectionStart? StartAt(IReadOnlyList<PositionAccount> accounts, DateTime openWindow)
    {
        var value = 0m;
        var counted = 0;
        var carried = new List<CarriedFigure>();

        foreach (var account in accounts)
        {
            if (LatestAtOrBefore(account.Snapshots, openWindow) is not { } latest)
                continue;

            counted++;
            value += latest.Value;

            if (latest.Key < openWindow)
                carried.Add(new CarriedFigure(account.Name, latest.Key, latest.Value));
        }

        return counted == 0 ? null : new ProjectionStart(openWindow, value, carried.AsReadOnly());
    }

    /// <summary>
    /// Each month after the open window up to the horizon, or null where too little has been recorded to project from.
    /// </summary>
    /// <param name="accounts">The accounts whose total is projected, closed ones already left out.</param>
    /// <param name="start">Where the projection starts, from <see cref="StartAt"/>.</param>
    /// <param name="horizonMonths">How many months ahead to project.</param>
    /// <param name="canFallBelowZero">
    /// Whether the figure can go below zero. Where it cannot, the line and the band's low stop at zero.
    /// </param>
    /// <param name="adjustments">
    /// Anything to add to each month's movement on top of the pace and shape, one for each month ahead, such as what
    /// cancelling a payment would save. Added before the floor, so an adjustment can never take a line below zero.
    /// </param>
    /// <remarks>
    /// Each month moves by the pace plus that month's shape. The pace is the average monthly movement over twice the
    /// horizon. The band either side is one standard deviation of the monthly movements over the same months, widened by
    /// the square root of how many months ahead it is.
    /// </remarks>
    public static IReadOnlyList<ProjectedMonth>? Project(IReadOnlyList<PositionAccount> accounts, ProjectionStart start,
        int horizonMonths, bool canFallBelowZero, IReadOnlyList<decimal>? adjustments = null)
    {
        if (horizonMonths is < 1 or > MaximumHorizonMonths)
            throw new ArgumentOutOfRangeException(nameof(horizonMonths),
                $"A projection reaches from 1 to {MaximumHorizonMonths} months ahead.");

        if (adjustments is not null && adjustments.Count != horizonMonths)
            throw new ArgumentException("There must be one adjustment for each month ahead.", nameof(adjustments));

        var openWindow = start.Month;

        // The lookback's first reading, which its first movements are measured from
        var lookbackStart = openWindow.AddMonths(-horizonMonths * LookbackMonthsPerMonthAhead);

        if (RecordedMonths(accounts, lookbackStart, openWindow) < MinimumRecordedMonths)
            return null;

        var byAccount = accounts
            .Select(account => SpreadMovements(account, lookbackStart, openWindow))
            .ToList();

        // Each account's own average, added up, so a month one account is not recorded for yet does not pull the pace
        // down for all the others. Where every account is recorded every month, it is the average of the type's movements.
        var pace = byAccount.Where(m => m.Count > 0).Sum(m => m.Values.Average());

        // The spread is of the type's movements as a whole, so money moving between two of its accounts cancels out
        // rather than widening the band
        var typeMovements = byAccount
            .SelectMany(m => m)
            .GroupBy(m => m.Key)
            .Select(g => g.Sum(m => m.Value))
            .ToList();

        if (SeriesAnalysis.SampleStandardDeviation(typeMovements) is not { } spread)
            return null;

        var shapes = Shapes(accounts, openWindow, horizonMonths);

        var months = new List<ProjectedMonth>();
        var value = start.Value;

        for (var ahead = 1; ahead <= horizonMonths; ahead++)
        {
            // Carries on from where the line was drawn, so money that has run out cannot run out further
            value += pace + shapes[ahead - 1] + (adjustments?[ahead - 1] ?? 0);
            if (!canFallBelowZero)
                value = Math.Max(0m, value);

            // Monthly wobble builds up with the square root of the months it has had, not with the months themselves
            var halfWidth = spread * (decimal)Math.Sqrt(ahead);
            var low = value - halfWidth;

            months.Add(new ProjectedMonth(openWindow.AddMonths(ahead), value,
                canFallBelowZero ? low : Math.Max(0m, low), value + halfWidth));
        }

        return months.AsReadOnly();
    }

    // The months from the first to the last, both included, where any of the accounts has a figure
    private static int RecordedMonths(IEnumerable<PositionAccount> accounts, DateTime first, DateTime last)
        => accounts
            .SelectMany(a => a.Snapshots.Months)
            .Where(month => month >= first && month <= last)
            .Distinct()
            .Count();

    // An account's movement for each month after the first given, up to the last. A change across a gap is spread evenly
    // over the months it covers, so pace and spread can be measured however patchily the months were recorded. Only for
    // those: the shape takes real one-month movements, or a December spike would be smeared into November. A reading
    // before the lookback still measures the movement into it.
    private static IReadOnlyDictionary<DateTime, decimal> SpreadMovements(PositionAccount account, DateTime after,
        DateTime upTo)
    {
        var movements = new Dictionary<DateTime, decimal>();
        KeyValuePair<DateTime, decimal>? previous = null;

        foreach (var reading in account.Snapshots.Values)
        {
            if (reading.Key > upTo)
                break;

            if (previous is { } last && reading.Key > after)
            {
                var months = MonthsBetween(last.Key, reading.Key);
                var share = (reading.Value - last.Value) / months;

                for (var step = 1; step <= months; step++)
                {
                    var month = last.Key.AddMonths(step);
                    if (month > after)
                        movements[month] = share;
                }
            }

            previous = reading;
        }

        return movements.AsReadOnly();
    }

    // Each month's real one-month movement, added up across the accounts recorded at both ends of it. A month is absent
    // where no account was.
    private static IReadOnlyDictionary<DateTime, decimal> MonthlyMovements(IEnumerable<PositionAccount> accounts)
    {
        var movements = new Dictionary<DateTime, decimal>();

        foreach (var account in accounts)
            foreach (var reading in account.Snapshots.Values)
                if (account.Snapshots.TryGetValue(reading.Key.AddMonths(-1), out var previous))
                    movements[reading.Key] = movements.GetValueOrDefault(reading.Key) + reading.Value - previous;

        return movements.AsReadOnly();
    }

    // For each month ahead, how the same month moved in each of up to three earlier years against that year's own average
    // movement, averaged over the years it was recorded in. Nothing where it never was, which leaves the pace alone.
    //
    // Each earlier year is the twelve months ending at the open window that many years back. Every month up to a year
    // ahead is therefore compared with a month already recorded. Across a whole year of recorded months the shape adds up
    // to nothing, so it decides the path while the pace decides where a year ends up.
    private static IReadOnlyList<decimal> Shapes(IEnumerable<PositionAccount> accounts, DateTime openWindow,
        int horizonMonths)
    {
        var movements = MonthlyMovements(accounts);

        var yearAverages = new Dictionary<int, decimal>();
        for (var yearsBack = 1; yearsBack <= ShapeYears; yearsBack++)
        {
            var yearEnd = openWindow.AddYears(1 - yearsBack);
            var yearStart = yearEnd.AddYears(-1);

            var inYear = movements
                .Where(m => m.Key > yearStart && m.Key <= yearEnd)
                .Select(m => m.Value)
                .ToList();

            if (inYear.Count > 0)
                yearAverages[yearsBack] = inYear.Average();
        }

        var shapes = new List<decimal>();

        for (var ahead = 1; ahead <= horizonMonths; ahead++)
        {
            var month = openWindow.AddMonths(ahead);
            var earlier = new List<decimal>();

            for (var yearsBack = 1; yearsBack <= ShapeYears; yearsBack++)
                if (movements.TryGetValue(month.AddYears(-yearsBack), out var movement)
                    && yearAverages.TryGetValue(yearsBack, out var average))
                    earlier.Add(movement - average);

            shapes.Add(earlier.Count == 0 ? 0 : earlier.Average());
        }

        return shapes.AsReadOnly();
    }

    private static KeyValuePair<DateTime, decimal>? LatestAtOrBefore(MonthlySeries series, DateTime month)
    {
        KeyValuePair<DateTime, decimal>? latest = null;

        foreach (var reading in series.Values)
        {
            if (reading.Key > month)
                break;

            latest = reading;
        }

        return latest;
    }

    private static int MonthsBetween(DateTime first, DateTime last)
        => (last.Year - first.Year) * 12 + last.Month - first.Month;
}
