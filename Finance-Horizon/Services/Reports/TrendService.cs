using FH.Data.Enums;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Services.Verdicts;
using Finance_Horizon.Services.Verdicts.Questions;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Report 8b: whether each kind of money is rising, flat or falling, as tiles for the Dashboard and Financial Verdicts.
/// </summary>
/// <remarks>
/// Judged exactly as every verdict judges the same type, from the same request's findings and the same votes, so a tile
/// states the direction the answers beside it state. It used to be a measurement of its own, one smoothed series over a
/// year, and read flat above cards that all said falling.
/// </remarks>
public class TrendService
{
    private readonly PositionsCache _positions;
    private readonly SignalFindings _findings;

    public TrendService(PositionsCache positions,
        SignalFindings findings)
    {
        _positions = positions;
        _findings = findings;
    }

    /// <summary>A tile for each type with open accounts, in the order account types are listed everywhere else.</summary>
    public async Task<IReadOnlyList<DirectionTile>> GetTiles()
    {
        var data = await _positions.Get();

        // The year up to the open window, each point averaging the months before it, for the sparkline's shape
        var months = Enumerable.Range(0, SeriesAnalysis.WobbleBaselineMonths + 1)
            .Select(i => data.OpenWindow.AddMonths(i - SeriesAnalysis.WobbleBaselineMonths))
            .ToList();

        var tiles = new List<DirectionTile>();

        foreach (var type in Enum.GetValues<AccountType>())
        {
            var accounts = PositionAnalysis.OpenAccounts(data, type);
            if (accounts.Count == 0)
                continue;

            // Nothing read alongside: what a type comes to rests on its votes alone
            var dimension = QuestionDimensions.ForType(type, DimensionRole.Lead);
            var result = VerdictAnalysis.Judge(dimension,
                await _findings.For(dimension.Votes, dimension.Subject), []);

            var sparkline = SeriesAnalysis
                .RollingMean(PositionAnalysis.Total(accounts).Totals, SeriesAnalysis.SmoothingMonths, months)
                .Averages.Values
                .Select(v => v.Value)
                .ToList()
                .AsReadOnly();

            tiles.Add(new DirectionTile(type, result, sparkline));
        }

        return tiles.AsReadOnly();
    }
}
