namespace Finance_Horizon.Models.Reports;

/// <summary>
/// A value for each month, where a month with nothing recorded is simply absent.
/// </summary>
/// <remarks>
/// Every report read from snapshots is built from these. Read-only once built, so one can be shared between reports and
/// between requests. Months are keyed by their first day, the same form <see cref="ReportRange.GetPeriods"/> returns.
/// </remarks>
public sealed class MonthlySeries
{
    private readonly SortedList<DateTime, decimal> _values = new();

    public MonthlySeries(IEnumerable<KeyValuePair<DateTime, decimal>> values)
    {
        foreach (var (month, value) in values)
            _values.Add(FirstDayOf(month), value);
    }

    public static MonthlySeries Empty { get; } = new([]);

    public bool IsEmpty => _values.Count == 0;

    /// <summary>The earliest month with a value, or null where there is none.</summary>
    public DateTime? FirstMonth => IsEmpty ? null : _values.Keys[0];

    /// <summary>Every month with a value, oldest first.</summary>
    public IEnumerable<DateTime> Months => _values.Keys;

    /// <summary>Every month and its value, oldest first.</summary>
    public IEnumerable<KeyValuePair<DateTime, decimal>> Values => _values;

    public bool TryGetValue(DateTime month, out decimal value)
        => _values.TryGetValue(FirstDayOf(month), out value);

    private static DateTime FirstDayOf(DateTime date) => new(date.Year, date.Month, 1);
}
