using Finance_Horizon.Enums.Verdicts;

namespace Finance_Horizon.Models.Reports;

/// <summary>
/// One row of trend tiles: three readings of the same kind, one for each account type the user has.
/// </summary>
/// <param name="Id">A fixed slug from <see cref="ReportIdDictionary"/>, which a dashboard panel stores.</param>
/// <param name="Question">What the row answers, as the catalogue and the picker lead people to it.</param>
/// <param name="Measure">What each tile in the row is judged on, which decides the dimension behind it.</param>
/// <param name="SparklineMonths">How many months the tiles' sparklines draw, which should be what the row reads.</param>
public sealed record TrendRowDefinition(
    string Id,
    string Title,
    string Question,
    string Icon,
    DimensionMeasure Measure,
    int SparklineMonths);

/// <summary>
/// Every row of trend tiles there is.
/// </summary>
/// <remarks>
/// One list, read by the service that builds the tiles and by the dashboard's panel catalogue alike, so a row cannot
/// be drawn without being offerable or offered without being drawable.
/// <para>
/// <b>Types are never mixed.</b> Each row reads each type on its own and says one thing about it, because a savings
/// balance, a current account float and what is owed on a card mean three different things. That is the rule the whole
/// of the reporting rests on, and it is why these are rows of three tiles rather than one figure each.
/// </para>
/// </remarks>
public static class TrendRows
{
    private const int Year = 12;

    /// <summary>The long run rows read five years, so their sparklines draw the same stretch.</summary>
    private const int FiveYears = 60;

    public static TrendRowDefinition Direction { get; } = new(
        ReportIdDictionary.TrendDirection,
        "Which way things are heading",
        "Is each kind of money rising, flat or falling?",
        "bi bi-speedometer2",
        DimensionMeasure.Direction,
        Year);

    public static TrendRowDefinition Trajectory { get; } = new(
        ReportIdDictionary.TrendTrajectory,
        "The long run",
        "Has each kind of money crept one way across the years?",
        "bi bi-graph-up-arrow",
        DimensionMeasure.Drift,
        FiveYears);

    public static TrendRowDefinition Settled { get; } = new(
        ReportIdDictionary.TrendSettled,
        "How settled",
        "Has each kind of money held one level, or moved to another?",
        "bi bi-align-middle",
        DimensionMeasure.Settledness,
        FiveYears);

    /// <summary>After the rows above, since static initialisers run in the order they are written.</summary>
    public static IReadOnlyList<TrendRowDefinition> All { get; } = [Direction, Trajectory, Settled];

    /// <summary>
    /// The row an id names, falling back to the direction row.
    /// </summary>
    /// <remarks>
    /// A panel stored before the rows had ids of their own carries no id at all, and one naming a row that has since
    /// gone carries an id nothing answers to. Both read as the direction row, which is the one that existed when a
    /// panel could not say which it meant. Falling back rather than refusing is what keeps a dashboard drawing: a panel
    /// that cannot resolve is left out of the layout entirely, with nothing said to the user about why.
    /// </remarks>
    public static TrendRowDefinition For(string? id)
        => All.FirstOrDefault(r => string.Equals(r.Id, id, StringComparison.OrdinalIgnoreCase)) ?? Direction;
}

/// <summary>A row of trend tiles, built.</summary>
/// <param name="Tiles">One for each account type the user has open accounts of, in the order types are listed.</param>
public sealed record TrendRow(TrendRowDefinition Definition, IReadOnlyList<DirectionTile> Tiles);
