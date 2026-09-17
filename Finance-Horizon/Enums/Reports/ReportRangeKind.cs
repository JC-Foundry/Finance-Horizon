namespace Finance_Horizon.Enums.Reports;

/// <summary>How a report's range is counted back from the open window's month.</summary>
public enum ReportRangeKind
{
    /// <summary>Consecutive months, ending at the open window's month.</summary>
    Months,

    /// <summary>
    /// Years counted month to month, so September to September. A rolling year is never partial.
    /// </summary>
    RollingYears
}
