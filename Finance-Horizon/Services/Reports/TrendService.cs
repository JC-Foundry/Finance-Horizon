using FH.Data.Enums;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Verdicts;
using Finance_Horizon.Services.Verdicts.Questions;

namespace Finance_Horizon.Services.Reports;

/// <summary>
/// Reports 8b, 8f and 8g: three readings of each kind of money, as rows of tiles for the Dashboard and Financial
/// Verdicts.
/// </summary>
/// <remarks>
/// Each tile is judged exactly as the question behind it judges the same subject, from the same request's findings and
/// the same votes, so a tile states what its card states. The tiles used to be a measurement of their own and read flat
/// above cards that all said falling.
/// <para>
/// Rows are held once measured, since a layout drawing the same row twice should not judge it twice, and questions are
/// answered one after another because the findings they share are not safe to read from two at once.
/// </para>
/// </remarks>
public class TrendService
{
    private readonly PositionsCache _positions;
    private readonly SignalFindings _findings;

    private readonly Dictionary<string, TrendRow> _rows = new(StringComparer.OrdinalIgnoreCase);

    public TrendService(PositionsCache positions,
        SignalFindings findings)
    {
        _positions = positions;
        _findings = findings;
    }

    /// <summary>Every row, in the order they are listed.</summary>
    public async Task<IReadOnlyList<TrendRow>> GetRows()
    {
        var rows = new List<TrendRow>();
        foreach (var definition in TrendRows.All)
            rows.Add(await GetRow(definition));

        return rows.AsReadOnly();
    }

    /// <summary>
    /// One row, by the id a panel stored. An id naming no row reads as the direction row rather than as nothing.
    /// </summary>
    public Task<TrendRow> GetRow(string? id) => GetRow(TrendRows.For(id));

    private async Task<TrendRow> GetRow(TrendRowDefinition definition)
    {
        if (_rows.TryGetValue(definition.Id, out var held))
            return held;

        var data = await _positions.Get();

        // The months the sparkline draws, ending at the open window
        var months = Enumerable.Range(0, definition.SparklineMonths + 1)
            .Select(i => data.OpenWindow.AddMonths(i - definition.SparklineMonths))
            .ToList();

        var tiles = new List<DirectionTile>();

        foreach (var type in Enum.GetValues<AccountType>())
        {
            var accounts = PositionAnalysis.OpenAccounts(data, type);
            if (accounts.Count == 0)
                continue;

            // Nothing read alongside: what a type comes to rests on its votes alone
            var dimension = DimensionFor(definition.Measure, type);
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

        var row = new TrendRow(definition, tiles.AsReadOnly());
        _rows[definition.Id] = row;

        return row;
    }

    // The same dimension the question behind the row declares, so a tile and its card can never disagree
    private static VerdictDimension DimensionFor(DimensionMeasure measure, AccountType type) => measure switch
    {
        DimensionMeasure.Drift => QuestionDimensions.Drift(SubjectOf(type), DimensionRole.Lead),
        DimensionMeasure.Settledness => QuestionDimensions.Settled(SubjectOf(type), DimensionRole.Lead),
        _ => QuestionDimensions.ForType(type, DimensionRole.Lead)
    };

    private static SignalSubject SubjectOf(AccountType type) => type switch
    {
        AccountType.Savings => SignalSubject.Savings,
        AccountType.Debit => SignalSubject.Debit,
        AccountType.Credit => SignalSubject.Credit,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not an account type a tile can state.")
    };
}
