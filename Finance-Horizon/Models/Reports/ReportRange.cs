using System.Diagnostics.CodeAnalysis;
using Finance_Horizon.Enums.Reports;

namespace Finance_Horizon.Models.Reports;

/// <summary>
/// How far back a report looks, counted back from the open window's month.
/// </summary>
/// <remarks>
/// A fixed set rather than any date to any date, which is why the constructor is private: every range a report can be
/// asked for is one of the instances below.
/// <para>
/// A kind and a count rather than a flat list of names, so calendar years can arrive as a third kind without renaming
/// anything.
/// </para>
/// </remarks>
public sealed record ReportRange
{
    public static readonly ReportRange ThreeMonths = new(ReportRangeKind.Months, 3);
    public static readonly ReportRange SixMonths = new(ReportRangeKind.Months, 6);
    public static readonly ReportRange NineMonths = new(ReportRangeKind.Months, 9);
    public static readonly ReportRange TwelveMonths = new(ReportRangeKind.Months, 12);

    public static readonly ReportRange ThreeYears = new(ReportRangeKind.RollingYears, 3);
    public static readonly ReportRange FiveYears = new(ReportRangeKind.RollingYears, 5);
    public static readonly ReportRange EightYears = new(ReportRangeKind.RollingYears, 8);
    public static readonly ReportRange TenYears = new(ReportRangeKind.RollingYears, 10);

    /// <summary>Every range there is, shortest first.</summary>
    /// <remarks>After the instances above, since static initialisers run in the order they are written.</remarks>
    public static IReadOnlyList<ReportRange> All { get; } =
    [
        ThreeMonths, SixMonths, NineMonths, TwelveMonths,
        ThreeYears, FiveYears, EightYears, TenYears
    ];

    public ReportRangeKind Kind { get; }
    public int Count { get; }

    private ReportRange(ReportRangeKind kind, int count)
    {
        Kind = kind;
        Count = count;
    }

    /// <summary>How the range is written in an address, such as <c>6m</c> or <c>5y</c>.</summary>
    public string Slug => Kind switch
    {
        ReportRangeKind.Months => $"{Count}m",
        ReportRangeKind.RollingYears => $"{Count}y",
        _ => throw new InvalidOperationException($"Range kind {Kind} has no slug.")
    };

    public string Display => Kind switch
    {
        ReportRangeKind.Months => $"{Count} months",
        ReportRangeKind.RollingYears => $"{Count} years",
        _ => throw new InvalidOperationException($"Range kind {Kind} has no display name.")
    };

    /// <summary>How many months apart a figure is plotted where a range is too long to draw every one.</summary>
    private const int LongRangePlotStep = 3;

    /// <summary>The longest rolling range still plotted every month.</summary>
    private const int DenselyPlottedYears = 5;

    /// <summary>
    /// The months this range reads, ending at the open window's month.
    /// </summary>
    /// <param name="openWindow">The month the application is asking for. Any day within it will do.</param>
    /// <remarks>
    /// <b>The anchors a range is measured between are not the months it draws.</b> A rolling year range is anchored a
    /// year apart, because a movement across it is the change between the year's two ends and a commitment is the total
    /// across it, but a balance has a figure for every month in between and drawing only the anchors threw almost all of
    /// them away: three years drew four points from thirty-seven recorded months.
    /// <para>
    /// So the spans are built from the anchors and the readings are not. Up to
    /// <see cref="DenselyPlottedYears"/> years every month is drawn; beyond that every third, which keeps a decade
    /// readable rather than noisy and is the only place any figure is passed over.
    /// </para>
    /// <para>
    /// The step is counted back from the open window, so the latest month is never the one dropped and the grid moves
    /// with the window rather than with the calendar.
    /// </para>
    /// </remarks>
    public ReportPeriods GetPeriods(DateTime openWindow)
    {
        var end = new DateTime(openWindow.Year, openWindow.Month, 1);

        // Count + 1 anchors, so the count is the time covered: six months back from September is March
        var anchors = Enumerable.Range(0, Count + 1)
            .Select(i => StepFrom(end, i - Count))
            .ToList();

        var spans = anchors
            .Zip(anchors.Skip(1), (from, to) => new ReportSpan(from, to))
            .ToList();

        return new ReportPeriods(ReadingsFrom(anchors[0], end), spans.AsReadOnly());
    }

    /// <summary>
    /// Every month a figure is read at, oldest first.
    /// </summary>
    /// <remarks>
    /// Walked backwards from the open window and turned round, so the newest month is always read whatever the step
    /// leaves out. Both long ranges divide exactly by the step, so the oldest reading still lands on the range's first
    /// anchor.
    /// </remarks>
    private IReadOnlyList<DateTime> ReadingsFrom(DateTime first, DateTime last)
    {
        var step = Kind == ReportRangeKind.RollingYears && Count > DenselyPlottedYears ? LongRangePlotStep : 1;
        var readings = new List<DateTime>();

        for (var month = last; month >= first; month = month.AddMonths(-step))
            readings.Add(month);

        readings.Reverse();
        return readings.AsReadOnly();
    }

    // AddMonths and AddYears rather than arithmetic on the month number, so January rolls back into December. Every
    // date here is the first of its month, so no step can land on a day the month does not have.
    private DateTime StepFrom(DateTime month, int steps) => Kind switch
    {
        ReportRangeKind.Months => month.AddMonths(steps),
        ReportRangeKind.RollingYears => month.AddYears(steps),
        _ => throw new InvalidOperationException($"Range kind {Kind} cannot be stepped through.")
    };

    /// <summary>The range an address names. False for anything that is not one of <see cref="All"/>.</summary>
    public static bool TryParse(string? slug, [NotNullWhen(true)] out ReportRange? range)
    {
        range = All.FirstOrDefault(r => string.Equals(r.Slug, slug, StringComparison.OrdinalIgnoreCase));
        return range is not null;
    }
}
