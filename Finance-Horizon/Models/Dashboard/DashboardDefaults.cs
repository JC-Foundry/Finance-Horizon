using FH.Data.Models;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Models.Dashboard;

/// <summary>
/// The dashboard someone sees before they have built one of their own.
/// </summary>
/// <remarks>
/// Nothing is stored until the user changes something, so this is drawn rather than seeded. A blank page with a
/// "configure me" prompt would answer the question the dashboard exists to answer with a chore, so there is a useful
/// layout from the first visit and customising it is an improvement rather than a requirement.
/// <para>
/// Which way each kind of money is heading, across the full width, then the two questions that most directly follow
/// from it. Deliberately short: a default that fills the page leaves nothing to add.
/// </para>
/// </remarks>
public static class DashboardDefaults
{
    public static IReadOnlyList<DashboardPanel> Panels(string ownerId) =>
    [
        Panel(ownerId, row: 0, column: 0, PanelKind.Trend, ReportIdDictionary.TrendDirection),
        Panel(ownerId, row: 1, column: 0, PanelKind.Verdict, QuestionIdDictionary.WealthAccumulating),
        Panel(ownerId, row: 1, column: 1, PanelKind.Verdict, QuestionIdDictionary.SavingsGrowing)
    ];

    private static DashboardPanel Panel(string ownerId, ushort row, ushort column, PanelKind kind, string? targetId)
        => new()
        {
            OwnerId = ownerId,
            Row = row,
            Column = column,
            Span = PanelSpan.Auto,
            Kind = kind,
            TargetId = targetId
        };
}
