namespace Finance_Horizon.Enums.Reports;

/// <summary>How a category chart is drawn.</summary>
/// <remarks>
/// A pie or a doughnut draws shares of a whole, so every slice has to belong to one legitimate total.
/// </remarks>
public enum CategoryStyle
{
    Pie,
    Doughnut,
    Bar
}
