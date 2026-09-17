using Finance_Horizon.Enums.Reports;

namespace Finance_Horizon.Models.Reports;

/// <summary>
/// One entry in the report catalogue: what a report is called, the question it answers, and what its filter offers.
/// </summary>
/// <param name="Id">A fixed slug from <see cref="ReportIdDictionary"/>.</param>
/// <param name="Question">The question the report answers, which is how the catalogue leads people to it.</param>
/// <param name="Icon">A Bootstrap Icons class, for example <c>bi bi-graph-up</c>.</param>
/// <param name="Subject">What the filter can narrow the report to, if anything.</param>
/// <param name="Ranges">The ranges the report offers, in the order they are listed. Empty for a report with no range.</param>
/// <param name="DefaultRange">
/// The range shown when none is asked for: one of <paramref name="Ranges"/>, or null where there are none.
/// </param>
public sealed record ReportDefinition(
    string Id,
    string Title,
    string Question,
    string Icon,
    ReportSubject Subject,
    IReadOnlyList<ReportRange> Ranges,
    ReportRange? DefaultRange)
{
    /// <summary>Choices particular to this report, such as a window or a view.</summary>
    public IReadOnlyList<ReportOption> Options { get; init; } = [];

    public bool HasRange => Ranges.Count > 0;

    public bool Offers(ReportRange range) => Ranges.Contains(range);
}

/// <summary>A choice particular to one report, offered as a fixed set of values.</summary>
/// <param name="Key">The name the choice is posted under.</param>
/// <param name="DefaultValue">
/// The value used where none is posted, or one the choice does not offer. One of <paramref name="Choices"/>.
/// </param>
public sealed record ReportOption(string Key, string Label, IReadOnlyList<ReportChoice> Choices, string DefaultValue)
{
    public bool Allows(string? value) => Choices.Any(c => c.Value == value);
}

/// <summary>One value on offer, and how it reads.</summary>
public sealed record ReportChoice(string Value, string Label);

/// <summary>What a report has been asked to show, already checked against its definition.</summary>
/// <param name="Range">The range to show, or null for a report that offers none.</param>
/// <param name="AccountIds">The accounts chosen. Empty means none were chosen, not that nothing is shown.</param>
/// <param name="PaymentIds">The recurring payments chosen, read the same way.</param>
/// <param name="Options">Every option the report declares, each with its value.</param>
public sealed record ReportFilter(
    ReportRange? Range,
    IReadOnlyList<string> AccountIds,
    IReadOnlyList<string> PaymentIds,
    IReadOnlyDictionary<string, string> Options)
{
    /// <summary>The range, for a report that always has one.</summary>
    public ReportRange RequiredRange
        => Range ?? throw new InvalidOperationException("This report was built without a range.");
}

/// <summary>A report once built: what was asked for, and what came back.</summary>
public sealed record ReportResult(ReportDefinition Definition, ReportFilter Filter, IReadOnlyList<ReportBlock> Blocks);

/// <summary>A built report, as its partial draws it.</summary>
/// <param name="IsRefresh">
/// Whether it is drawn on its own in answer to a filter change, rather than as part of a whole page. Only then does it
/// bring its own component scripts, since on a whole page the layout's script manager already runs them.
/// </param>
/// <param name="ShowFilters">
/// Whether the report brings its own range and option pickers. False on the dashboard, where a panel shows a report at
/// its defaults: a filter there would either make the dashboard a second Reports section, or reset on every visit,
/// since filters travel with a refresh rather than being stored.
/// </param>
public sealed record ReportView(ReportResult Report, bool IsRefresh, bool ShowFilters = true)
{
    /// <summary>
    /// The view data key the chart partials read to know their own pickers and toggles are not wanted.
    /// </summary>
    /// <remarks>
    /// A report's filters are not all in one place: the range and its options sit above it, but each chart carries its
    /// own account picker, and a projection carries the payments it can be asked to cancel. Those are inside the blocks,
    /// several partials down, so the answer travels in view data rather than through the model of every block there is.
    /// Always set, never merely left absent, so it cannot be read as false by accident.
    /// </remarks>
    public const string HideFiltersKey = "ReportHideFilters";
}

/// <summary>
/// The months a range reads, counted back from the open window's month.
/// </summary>
/// <param name="Readings">
/// Where a figure such as a balance is read, oldest first, each the first day of its month. One more than the range's
/// count, because the count is the time a range covers rather than the points it draws: six months is March to
/// September, and three years is September to the September three years later.
/// </param>
/// <param name="Spans">
/// The stretches from one reading to the next, oldest first, one for each month or year of the range. A movement is
/// measured across a span, and a commitment is totalled over one.
/// </param>
/// <remarks>
/// A balance chart and a movement chart of the same range therefore cover exactly the same stretch of time: seven
/// balances from March to September, or six movements from April to September.
/// </remarks>
public sealed record ReportPeriods(IReadOnlyList<DateTime> Readings, IReadOnlyList<ReportSpan> Spans)
{
    public DateTime Start => Readings[0];

    /// <summary>The open window's month.</summary>
    public DateTime End => Readings[^1];
}

/// <summary>From one reading to the next.</summary>
/// <param name="From">The reading a movement is measured from. Not itself part of what the span covers.</param>
/// <param name="To">The reading a movement is measured to, and the last month the span covers.</param>
public sealed record ReportSpan(DateTime From, DateTime To)
{
    /// <summary>
    /// The first month the span covers, which is the one after <see cref="From"/>. A rolling year from September
    /// covers October to September.
    /// </summary>
    public DateTime FirstMonth => From.AddMonths(1);
}
