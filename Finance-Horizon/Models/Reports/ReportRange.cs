using System.Diagnostics.CodeAnalysis;
using Finance_Horizon.Enums;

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

    /// <summary>
    /// The months this range reads, ending at the open window's month.
    /// </summary>
    /// <param name="openWindow">The month the application is asking for. Any day within it will do.</param>
    public ReportPeriods GetPeriods(DateTime openWindow)
    {
        var end = new DateTime(openWindow.Year, openWindow.Month, 1);

        // Count + 1 readings, so the count is the time covered: six months back from September is March
        var readings = Enumerable.Range(0, Count + 1)
            .Select(i => StepFrom(end, i - Count))
            .ToList();

        var spans = readings
            .Zip(readings.Skip(1), (from, to) => new ReportSpan(from, to))
            .ToList();

        return new ReportPeriods(readings.AsReadOnly(), spans.AsReadOnly());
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
