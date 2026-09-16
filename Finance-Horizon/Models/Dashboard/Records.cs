using FH.Data.Models;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Models.Dashboard;

/// <summary>
/// One thing that can be a panel: what it is called, what it answers, and how it prefers to be sized.
/// </summary>
/// <remarks>
/// Assembled from the report catalogue, the question catalogue and the trend tiles, so the dashboard has one list to
/// validate a stored panel against, to offer when adding one, and to draw from. The report and question catalogues stay
/// unaware they are being embedded: the dashboard's opinion of them lives here.
/// </remarks>
/// <param name="TargetId">Null for a panel with no catalogue behind it, which is the trend tiles alone.</param>
/// <param name="PreferredSpan">
/// The span a panel is added as, which the user is free to change. A preference rather than a rule: a year of months is
/// easier to read across two columns, but someone may want it narrow and that is their business.
/// </param>
/// <param name="Page">Where the full thing lives, so a panel can link through to it. Null where there is nowhere to go.</param>
public sealed record PanelEntry(
    PanelKind Kind,
    string? TargetId,
    string Title,
    string Question,
    string Icon,
    PanelSpan PreferredSpan,
    string? Page)
{
    /// <summary>
    /// How the entry is posted from a form: its kind and its id together, since neither identifies it alone.
    /// </summary>
    /// <remarks>
    /// Report ids and question ids come from separate dictionaries with no shared namespace, so the kind has to travel
    /// with the id. Read back through the catalogue rather than parsed, which validates it at the same time.
    /// </remarks>
    public string Token => $"{Kind}:{TargetId}";
}

/// <summary>A panel as a page draws it, and whether the editor is open around it.</summary>
public sealed record DashboardPanelDisplay(DashboardPanelView Panel, bool IsCustomising);

/// <summary>
/// A modal that picks what a panel shows, used both for adding one and for changing one.
/// </summary>
/// <remarks>
/// One modal per add box and per panel, each carrying its own hidden position, since the modals here are opened by a
/// data attribute and there is nowhere to hand one a value as it opens.
/// </remarks>
/// <param name="Handler">The page handler the form posts to.</param>
public sealed record PanelPickerView(string ModalId, string Title, string Handler, string SubmitLabel)
{
    /// <summary>The panel being changed, where one is being changed rather than added.</summary>
    public PanelKey? Key { get; init; }

    /// <summary>The row to add to, or null for a row of its own. Read only when adding.</summary>
    public ushort? Row { get; init; }

    /// <summary>Whether the width is chosen here, which it is only when adding: a panel has a toggle of its own.</summary>
    public bool ShowSpan { get; init; }

    /// <summary>What to have selected when the modal opens.</summary>
    public string? SelectedToken { get; init; }
}

/// <summary>One panel, resolved and built, as the dashboard draws it.</summary>
/// <remarks>
/// Exactly one of the three contents is filled, decided by <see cref="PanelEntry.Kind"/>. A panel whose target no longer
/// resolves never becomes one of these: it is left out when the layout is built.
/// </remarks>
public sealed record DashboardPanelView(PanelKey Key, PanelSpan Span, PanelEntry Entry)
{
    public ReportResult? Report { get; init; }

    public VerdictAnswer? Verdict { get; init; }

    public IReadOnlyList<DirectionTile> Tiles { get; init; } = [];

    public int Columns => Span.Columns();
}

/// <summary>One row of the dashboard, and the panels across it.</summary>
public sealed record DashboardRow(ushort Row, IReadOnlyList<DashboardPanelView> Panels)
{
    /// <summary>
    /// The most grid columns a row holds.
    /// </summary>
    /// <remarks>
    /// Three, which is what the report pages already found: three charts do not divide into two columns, and three
    /// columns leave too little width for a year of months. A wide panel therefore leaves room for one ordinary one.
    /// </remarks>
    public const int ColumnLimit = 3;

    /// <summary>How many grid columns the row draws, which is what its panels' spans add up to.</summary>
    public int Columns => Panels.Sum(p => p.Columns);
}

/// <summary>A dashboard ready to draw.</summary>
/// <param name="IsDefault">
/// Whether this is the layout every user starts with rather than one they have built. Nothing is stored until they
/// change something, so the difference matters only to what the page offers them.
/// </param>
public sealed record DashboardLayout(IReadOnlyList<DashboardRow> Rows, bool IsDefault)
{
    public bool IsEmpty => Rows.Count == 0;

    /// <summary>
    /// Whether anything here is drawn by the charting library, which decides whether the page loads it at all.
    /// </summary>
    /// <remarks>
    /// The bundle runs to several megabytes, so it is loaded where it is needed rather than on every page. The trend
    /// tiles do not need it: their sparklines are inline SVG for exactly this reason.
    /// </remarks>
    public bool HasCharts => Rows.Any(r => r.Panels.Any(p => p.Entry.Kind == PanelKind.Report));
}
