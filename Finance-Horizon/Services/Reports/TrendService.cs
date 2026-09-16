using FH.Data.Enums;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Report 8b: whether each kind of money is rising, flat or falling, for the Dashboard.
/// </summary>
/// <remarks>
/// Not in the report catalogue. The verdict appears on the Dashboard only, which has nothing to configure, so it takes
/// no filter and judges over a fixed window.
/// </remarks>
public class TrendService
{
    // Smoothed first, over the window report 8a starts at, so a current account's swings with the pay cycle are not
    // read as a trend
    private const int SmoothingMonths = SeriesAnalysis.SmoothingMonths;

    /// <summary>
    /// The fixed window direction is judged over.
    /// </summary>
    /// <remarks>
    /// A year rather than six months, so a tile reads the same stretch a verdict's settled run does and the two sit
    /// beside each other on the Dashboard without appearing to disagree. A tile is still one measurement where a verdict
    /// weighs many, which is what the tile says of itself.
    /// </remarks>
    private const int DirectionWindowMonths = 12;

    private readonly PositionsCache _positions;

    public TrendService(PositionsCache positions)
    {
        _positions = positions;
    }

    /// <summary>A tile for each type with open accounts, in the order account types are listed everywhere else.</summary>
    public async Task<IReadOnlyList<DirectionTile>> GetTiles()
    {
        var data = await _positions.Get();
        var asAt = data.OpenWindow;

        // A year of movements ending at the open window, the first measured from the month before that year begins
        var spans = SeriesAnalysis.MonthlySpans(asAt.AddMonths(1 - SeriesAnalysis.WobbleBaselineMonths), asAt);
        var months = spans.Select(s => s.From).Append(asAt).ToList();

        var tiles = new List<DirectionTile>();

        foreach (var type in Enum.GetValues<AccountType>())
        {
            var accounts = PositionAnalysis.OpenAccounts(data, type);
            if (accounts.Count == 0)
                continue;

            var smoothed = SeriesAnalysis
                .RollingMean(PositionAnalysis.Total(accounts).Totals, SmoothingMonths, months)
                .Averages;

            var judgement = SeriesAnalysis.JudgeDirection(SeriesAnalysis.Movements(smoothed, spans), asAt,
                DirectionWindowMonths);

            tiles.Add(new DirectionTile(type, judgement, smoothed.Values.Select(v => v.Value).ToList().AsReadOnly()));
        }

        return tiles.AsReadOnly();
    }
}
