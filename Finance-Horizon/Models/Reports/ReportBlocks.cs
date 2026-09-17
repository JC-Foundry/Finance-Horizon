using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Models.InputModels;

namespace Finance_Horizon.Models.Reports;

/// <summary>One piece of a built report.</summary>
/// <remarks>
/// A report is a list of blocks rather than a single chart, because some of the strongest things this data says are
/// not charts: the verdict, a figure, a sentence.
/// </remarks>
public abstract record ReportBlock(string Title);

/// <summary>Named series of dated values, drawn against the periods of a range.</summary>
/// <param name="From">The first period on the axis.</param>
/// <param name="To">The last day or period on the axis.</param>
/// <param name="Interval">Whether the axis steps a month or a year at a time.</param>
/// <remarks>
/// The axis is given its bounds rather than left to fit the data, so a period missing at either end still shows as an
/// empty slot instead of the chart quietly covering less than was asked for.
/// </remarks>
public sealed record TimeSeriesChart(
    string Title,
    DateTime From,
    DateTime To,
    ReportRangeKind Interval,
    IReadOnlyList<ReportSeries> Series) : ReportBlock(Title)
{
    /// <summary>A line beneath the title, such as credit's reminder that lower is better.</summary>
    public string? Subtitle { get; init; }

    /// <summary>Whether the value axis starts at zero rather than fitting the data, for a chart about level.</summary>
    public bool ValueAxisFromZero { get; init; }

    /// <summary>What the chart can be narrowed by, such as accounts or payments. Empty where it cannot be.</summary>
    public IReadOnlyList<ReportPicker> Pickers { get; init; } = [];

    /// <summary>Labels pinned to points, such as where an account starts counting.</summary>
    public IReadOnlyList<ReportAnnotation> Annotations { get; init; } = [];

    /// <summary>
    /// Something the chart could not draw, said beneath its pickers, such as a projection there is not yet enough history
    /// for.
    /// </summary>
    public string? Notice { get; init; }

    /// <summary>Choices beneath the chart that change what it draws, such as payments to cancel, or null for none.</summary>
    public ReportToggles? Toggles { get; init; }

    public bool HasPoints => Series.Any(s => s.Points.Count > 0);
}

/// <summary>
/// Choices each switched on or off beneath a chart, posted with its report's filter, such as payments to cancel.
/// </summary>
/// <param name="Heading">What the choices are for.</param>
/// <param name="Field">The filter field the values switched on are posted as.</param>
/// <param name="Rows">Everything that can be switched on, in the order shown.</param>
/// <param name="Selected">The values switched on.</param>
/// <param name="EmptyText">What is said where there is nothing to switch on.</param>
public sealed record ReportToggles(
    string Heading,
    string Field,
    IReadOnlyList<ReportToggle> Rows,
    IReadOnlyList<string> Selected,
    string EmptyText)
{
    /// <summary>What the choices switched on add up to, already written, or null where none are.</summary>
    public string? Summary { get; init; }

    /// <summary>A line beneath the choices, such as what they assume.</summary>
    public string? Note { get; init; }
}

/// <summary>One choice in <see cref="ReportToggles"/>.</summary>
/// <param name="Value">What is posted when it is switched on.</param>
/// <param name="Amount">Its figure, already formatted.</param>
/// <param name="Detail">A line beneath the label, such as the account a payment is paid from, or null.</param>
public sealed record ReportToggle(string Value, string Label, string Amount, string? Detail);

/// <summary>
/// Something to say about a report as a whole, drawn above its other blocks rather than as a tab of its own.
/// </summary>
public sealed record ReportMessage(string Text) : ReportBlock(string.Empty);

/// <summary>One line, area, band or run of columns in a <see cref="TimeSeriesChart"/>.</summary>
/// <param name="Points">
/// In date order. A period with nothing recorded is left out rather than given an empty value, which is what makes a
/// line join across a gap.
/// </param>
public sealed record ReportSeries(string Name, TimeSeriesStyle Style, IReadOnlyList<ReportPoint> Points)
{
    /// <summary>A theme colour's token name, such as <c>primary</c>, or null to take the chart's own palette.</summary>
    public string? Colour { get; init; }

    public SeriesEmphasis Emphasis { get; init; } = SeriesEmphasis.Normal;

    /// <summary>
    /// How far behind the chart's subject the series sits, such as an earlier year: nothing for the subject itself. The
    /// chart draws a series fainter the further back it is.
    /// </summary>
    public int Distance { get; init; }

    /// <summary>
    /// Whether the series holds figures not recorded yet, such as a projection. Drawn dashed and with no marker on its
    /// points, since none of them is a reading.
    /// </summary>
    public bool IsProjected { get; init; }
}

/// <summary>A value on a date.</summary>
/// <param name="Date">
/// The first day of the month for a snapshot. A price is plotted on the day it took effect instead.
/// </param>
/// <param name="Tooltip">
/// What the tooltip says about the point, line by line. Written on the server, so figures are formatted in the
/// application's culture rather than the browser's.
/// </param>
public sealed record ReportPoint(DateTime Date, decimal Value, IReadOnlyList<string> Tooltip)
{
    /// <summary>
    /// A theme colour's token name for this point alone, where points on one series differ, as a movement's columns do
    /// by whether each is good news. Null to take the series' colour.
    /// </summary>
    public string? Colour { get; init; }

    /// <summary>The bottom of the band at this point, for a series drawn as a band. Null for every other series.</summary>
    public decimal? Low { get; init; }

    /// <summary>The top of the band at this point, for a series drawn as a band. Null for every other series.</summary>
    public decimal? High { get; init; }
}

/// <summary>
/// Lists of entries that stood out, such as unusual movements, with what they can be narrowed by.
/// </summary>
/// <param name="Lists">Each list, in the order they are shown.</param>
public sealed record ReportLists(string Title, IReadOnlyList<ReportList> Lists) : ReportBlock(Title)
{
    /// <summary>A line beneath the title, such as credit's reminder that lower is better.</summary>
    public string? Subtitle { get; init; }

    /// <summary>What the lists can be narrowed by. Empty where they cannot be.</summary>
    public IReadOnlyList<ReportPicker> Pickers { get; init; } = [];
}

/// <summary>One list within <see cref="ReportLists"/>.</summary>
/// <param name="EmptyText">What the list says where it has no entries.</param>
/// <param name="Entries">Newest first.</param>
public sealed record ReportList(string Heading, string EmptyText, IReadOnlyList<ReportListEntry> Entries);

/// <summary>One entry in a <see cref="ReportList"/>.</summary>
/// <param name="Amount">The entry's figure, already formatted.</param>
/// <param name="Details">Anything else worth saying about it, line by line, already formatted.</param>
/// <param name="Notes">Snapshot notes, already written as lines.</param>
public sealed record ReportListEntry(
    DateTime Month,
    string Label,
    string Amount,
    IReadOnlyList<string> Details,
    IReadOnlyList<string> Notes)
{
    /// <summary>A theme colour's token name for the figure, such as success where it is good news.</summary>
    public string? Colour { get; init; }
}

/// <summary>A label pinned to a point on a chart.</summary>
public sealed record ReportAnnotation(DateTime Date, decimal Value, string Text);

/// <summary>A multi-select, offered beside what it narrows.</summary>
/// <param name="Placeholder">What the picker says while nothing is chosen, which is when it narrows nothing.</param>
/// <param name="Choices">Everything that can be chosen.</param>
/// <param name="Selected">The values chosen, where any were.</param>
public sealed record ReportPicker(string Placeholder, IReadOnlyList<ReportChoice> Choices, IReadOnlyList<string> Selected)
{
    /// <summary>The filter field its choices are posted as.</summary>
    public string Field { get; init; } = nameof(ReportFilterInput.Accounts);

    /// <summary>What the picker is called for assistive technology, since it shows no label of its own.</summary>
    public string Label { get; init; } = "Accounts shown";
}

/// <summary>Labelled values, drawn as a pie, a doughnut or bars.</summary>
public sealed record CategoryChart(string Title, CategoryStyle Style, IReadOnlyList<ReportSlice> Slices)
    : ReportBlock(Title)
{
    /// <summary>What the slices add up to, already formatted, where adding them up is legitimate.</summary>
    public string? Total { get; init; }

    /// <summary>What the chart can be narrowed by. Empty where it cannot be.</summary>
    public IReadOnlyList<ReportPicker> Pickers { get; init; } = [];
}

/// <summary>One labelled value in a <see cref="CategoryChart"/>.</summary>
public sealed record ReportSlice(string Label, decimal Value)
{
    /// <summary>What the tooltip says about the slice, line by line, already formatted.</summary>
    public IReadOnlyList<string> Tooltip { get; init; } = [];
}
