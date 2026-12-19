namespace Finance_Horizon.Models.Reports;

/// <summary>
/// Every report's id: a fixed slug.
/// </summary>
/// <remarks>
/// Fixed strings rather than generated ids, so a report can be named in code, and on the page it sits on, without a
/// lookup.
/// </remarks>
public static class ReportIdDictionary
{
    /// <summary>Report 1: the total of each type's accounts over time.</summary>
    public const string AccountValue = "account-value";

    /// <summary>Report 3: how far each type's total moved, month to month or year to year.</summary>
    public const string Movement = "movement";

    /// <summary>Report 4: each type's total set against the same months in earlier years.</summary>
    public const string YearOnYear = "year-on-year";

    /// <summary>Report 6: what recurring payments cost over time, stacked.</summary>
    public const string RecurringPaymentCost = "recurring-payment-cost";

    /// <summary>Report 7: where the recurring payments running today go.</summary>
    public const string RecurringPaymentBreakdown = "recurring-payment-breakdown";

    /// <summary>Report 5: each account on its own, compared with the others of its type.</summary>
    public const string AccountComparison = "account-comparison";

    /// <summary>Report 8a: each type's total smoothed by a rolling average.</summary>
    public const string RollingAverage = "rolling-average";

    /// <summary>Report 8c: movements that stood out, for each account and each type's total.</summary>
    public const string UnusualMovements = "unusual-movements";

    /// <summary>Report 8e: where each type's total is heading over the coming months.</summary>
    public const string Projection = "projection";

    /// <summary>Report 8b: which way each type is heading over the last few months, as tiles.</summary>
    /// <remarks>
    /// The three tile rows have ids like any other report, so a dashboard panel can name one, even though no builder
    /// makes them and they appear on no report page.
    /// </remarks>
    public const string TrendDirection = "trend-direction";

    /// <summary>Report 8f: whether each type has crept one way across the years, as tiles.</summary>
    public const string TrendTrajectory = "trend-trajectory";

    /// <summary>Report 8g: whether each type has held one level across the years, as tiles.</summary>
    public const string TrendSettled = "trend-settled";
}
