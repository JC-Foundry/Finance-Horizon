using FH.Data.Enums;
using Finance_Horizon.Extensions;
using Finance_Horizon.Models.Reports;
using JC.Core.Extensions;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// One chart per account type, which most reports read from snapshots draw.
/// </summary>
/// <remarks>
/// What a figure means changes between types, so types never share a chart. A report only says what goes in each
/// chart. Which types get one, the accounts each can be narrowed to, and credit's reminder that lower is better are
/// settled here once.
/// </remarks>
public static class TypeCharts
{
    /// <summary>A credit card's figure is what is owed, so it reads the other way round to every other type.</summary>
    public const string CreditSubtitle = "Lower is better.";

    /// <summary>
    /// A chart for each type the user has open accounts of, in the order account types are listed everywhere else.
    /// </summary>
    public static IReadOnlyList<TypeChartSource> For(PositionsData data, ReportFilter filter)
    {
        var sources = new List<TypeChartSource>();

        foreach (var type in Enum.GetValues<AccountType>())
        {
            var open = PositionAnalysis.OpenAccounts(data, type);
            if (open.Count == 0)
                continue;

            var picker = new ReportPicker(
                $"All {type.ToDisplayName().ToLowerInvariant()} accounts",
                open.Select(a => new ReportChoice(a.Id, a.Name)).ToList().AsReadOnly(),
                open.Where(a => filter.AccountIds.Contains(a.Id)).Select(a => a.Id).ToList().AsReadOnly());

            sources.Add(new TypeChartSource(type, PositionAnalysis.SelectAccounts(data, type, filter.AccountIds),
                picker, open.Count));
        }

        return sources.AsReadOnly();
    }
}

/// <summary>What one type's chart is drawn from.</summary>
/// <param name="Accounts">The accounts the chart shows: the chosen ones of its type, or all of them where none were.</param>
/// <param name="Picker">Every open account of the type, and which were chosen.</param>
/// <param name="OpenAccountCount">How many open accounts the type has, whatever was chosen.</param>
public sealed record TypeChartSource(
    AccountType Type,
    IReadOnlyList<PositionAccount> Accounts,
    ReportPicker Picker,
    int OpenAccountCount)
{
    public string Title => Type.ToDisplayName();

    public string? Subtitle => Type.IsCredit() ? TypeCharts.CreditSubtitle : null;

    /// <summary>The type's theme colour, so it reads as the same colour in a report as in the ledger.</summary>
    public string Colour => Type.ThemeColour();

    /// <summary>Whether a rise is good news. It is for every type but credit, where a rise is more owed.</summary>
    public bool IsRiseAnImprovement => !Type.IsCredit();

    /// <summary>
    /// Whether the figure can go below zero. A current account can be overdrawn, but savings and what is owed on a card
    /// cannot.
    /// </summary>
    public bool CanFallBelowZero => Type.CanFallBelowZero();

    /// <summary>
    /// The theme colour a change is drawn in: success where it is good news, danger where it is not, and secondary where
    /// nothing moved. The meaning the theme already gives those colours.
    /// </summary>
    public string ColourOfChange(decimal change)
        => change == 0 ? "secondary" : change > 0 == IsRiseAnImprovement ? "success" : "danger";
}
