namespace Finance_Horizon.Enums.Reports;

/// <summary>How a series on a time series chart is drawn.</summary>
/// <remarks>
/// A style rather than a shape: every member draws the same named series of dated values, so a report can change how a
/// series looks without changing what it builds.
/// <para>
/// Stacked styles draw a total along their top edge. That is legitimate for recurring payments, and never for credit
/// alongside another account type.
/// </para>
/// </remarks>
public enum TimeSeriesStyle
{
    Line,

    /// <summary>A curve through each reading that never overshoots it.</summary>
    Spline,

    StepLine,
    Area,

    /// <summary>A filled curve through each reading that never overshoots it.</summary>
    SplineArea,

    StepArea,

    /// <summary>Several series sit side by side within each period.</summary>
    Column,

    StackedArea,
    StackedColumn,

    /// <summary>Layers that hold their value until it changes, stacked on one another, such as recurring payments.</summary>
    StackedStepArea,

    /// <summary>
    /// A curved band between a low and a high figure at each point, such as how far either way a projection could run.
    /// </summary>
    SplineRangeArea
}
