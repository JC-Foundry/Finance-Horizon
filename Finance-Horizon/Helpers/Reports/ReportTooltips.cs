using FH.Data.Enums;
using Finance_Horizon.Enums;
using Finance_Horizon.Models.Reports;
using JC.Core.Extensions;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// What a point's tooltip says, and how report figures read, written on the server.
/// </summary>
/// <remarks>
/// The chart formats on the client in the browser's culture. Writing the lines here keeps every figure in the
/// application's culture, as the rest of the application shows them.
/// </remarks>
public static class ReportTooltips
{
    // Enough to tell two notes apart, as the ledger shows them
    private const int NotePreviewLength = 120;

    /// <summary>How a month reads in report copy, such as September 2026.</summary>
    public const string MonthFormat = "MMMM yyyy";
    private const string DayFormat = "d MMMM yyyy";

    /// <summary>
    /// When, how much, how many accounts a total holds where it is one, and anything noted.
    /// </summary>
    /// <param name="nameAccounts">
    /// Whether each note says which account it belongs to, which a total gathering several accounts needs.
    /// </param>
    public static IReadOnlyList<string> Lines(DateTime month, decimal value, TotalCoverage? coverage,
        IEnumerable<ReportNote> notes, bool nameAccounts)
    {
        var lines = new List<string> { month.ToString(MonthFormat), value.ToString("C") };

        if (coverage is not null)
            lines.Add(coverage.Display);

        lines.AddRange(notes.Select(note => NoteLine(note, nameAccounts)));
        return lines.AsReadOnly();
    }

    /// <summary>
    /// A movement: when, by how much, between which figures, how many accounts each holds, and anything noted at its end.
    /// </summary>
    public static IReadOnlyList<string> MovementLines(Movement movement, TotalCoverage? fromCoverage,
        TotalCoverage? toCoverage, IEnumerable<ReportNote> notes)
    {
        var lines = new List<string>
        {
            movement.Span.To.ToString(MonthFormat),
            Signed(movement.Change),
            $"From {movement.From:C} in {movement.Span.From.ToString(MonthFormat)} to {movement.To:C}"
        };

        if (fromCoverage is not null && toCoverage is not null)
            lines.Add($"{fromCoverage.Display}, then {toCoverage.Display}");

        lines.AddRange(notes.Select(note => NoteLine(note, nameAccounts: true)));
        return lines.AsReadOnly();
    }

    /// <summary>
    /// A rolling average: when, the average, the actual total for the month, and how many months it averages.
    /// </summary>
    public static IReadOnlyList<string> AverageLines(DateTime month, decimal average, int monthsAveraged,
        decimal? actualTotal)
        =>
        [
            month.ToString(MonthFormat),
            $"Average {average:C}",
            actualTotal is { } total ? $"Total {total:C}" : "No total recorded this month",
            monthsAveraged == 1 ? "Averages 1 month" : $"Averages {monthsAveraged} months"
        ];

    /// <summary>
    /// A figure from an earlier year: the month it really belongs to, the figure, and how this year compares with it.
    /// </summary>
    public static IReadOnlyList<string> EarlierYearLines(DateTime month, decimal value, decimal? thisYear)
    {
        var lines = new List<string> { month.ToString(MonthFormat), value.ToString("C") };

        if (thisYear is { } current)
        {
            var difference = current - value;
            lines.Add(difference == 0
                ? "This year is the same"
                : $"This year is {Math.Abs(difference):C} {(difference > 0 ? "higher" : "lower")}");
        }

        return lines.AsReadOnly();
    }

    /// <summary>
    /// Where a projection starts: when, how much, how many accounts were recorded that month, each account counted at an
    /// earlier month's figure, and anything noted.
    /// </summary>
    public static IReadOnlyList<string> ProjectionStartLines(ProjectionStart start, TotalCoverage? coverage,
        IEnumerable<ReportNote> notes)
    {
        var lines = new List<string> { start.Month.ToString(MonthFormat), start.Value.ToString("C") };

        if (coverage is not null)
            lines.Add(coverage.Display);

        lines.AddRange(start.CarriedForward.Select(carried =>
            $"{carried.AccountName}: {carried.Value:C} as recorded in {carried.Month.ToString(MonthFormat)}"));

        lines.AddRange(notes.Select(note => NoteLine(note, nameAccounts: true)));
        return lines.AsReadOnly();
    }

    /// <summary>
    /// A projected month: when, where the figure is heading, how far either way it could run, and how far it is from the
    /// projection without cancelling, where payments were cancelled.
    /// </summary>
    public static IReadOnlyList<string> ProjectedLines(ProjectedMonth month, ProjectedMonth? withoutCancelling = null)
    {
        var lines = new List<string>
        {
            month.Month.ToString(MonthFormat),
            $"Projected {month.Value:C}",
            $"High {month.High:C}",
            $"Low {month.Low:C}"
        };

        if (withoutCancelling is not null)
        {
            var difference = month.Value - withoutCancelling.Value;
            lines.Add(difference == 0
                ? "The same as without cancelling"
                : $"{Math.Abs(difference):C} {(difference > 0 ? "more" : "less")} than without cancelling");
        }

        return lines.AsReadOnly();
    }

    /// <summary>A month of the projection without cancelling, drawn beside a what-if: when, and the figure.</summary>
    public static IReadOnlyList<string> WithoutCancellingLines(ProjectedMonth month)
        => [month.Month.ToString(MonthFormat), $"Without cancelling {month.Value:C}"];

    /// <summary>
    /// What cancelling payments saves a month, and how far apart the projections with and without cancelling end.
    /// </summary>
    /// <param name="endDifference">The gap between the two projections in their last month, either way round.</param>
    /// <param name="isRiseAnImprovement">Whether the saving adds to the figure, rather than taking away what is owed.</param>
    public static string CancellingSummary(int cancelled, decimal perMonth, decimal endDifference, DateTime end,
        bool isRiseAnImprovement)
        => $"Cancelling {(cancelled == 1 ? "this" : "these")} saves {perMonth:C} a month, "
           + $"{Math.Abs(endDifference):C} {(isRiseAnImprovement ? "more" : "less owed")} by {end.ToString(MonthFormat)}.";

    /// <summary>
    /// A recurring payment on a day: the day, what it costs as an equivalent, and what is actually billed.
    /// </summary>
    public static IReadOnlyList<string> CommitmentLines(DateTime day, decimal equivalent, CommitmentUnit unit,
        CommitmentPayment payment)
    {
        var rate = CommitmentAnalysis.RateOn(payment, day);

        if (equivalent == 0 || rate is null)
            return [day.ToString(DayFormat), "Not running"];

        return [day.ToString(DayFormat), $"{equivalent:C} {PerUnit(unit)}", Billed(rate, payment.Occurrence)];
    }

    /// <summary>
    /// One payment in a breakdown: what it costs as an equivalent, what is actually billed, and its share of the total.
    /// </summary>
    public static IReadOnlyList<string> SliceLines(decimal cost, decimal total, CommitmentUnit unit, CommitmentRate? rate,
        PaymentOccurrence occurrence)
    {
        var lines = new List<string> { $"{cost:C} {PerUnit(unit)}" };

        if (rate is not null)
            lines.Add(Billed(rate, occurrence));

        if (total > 0)
            lines.Add($"{cost / total:P0} of the total");

        return lines.AsReadOnly();
    }

    /// <summary>How an equivalent reads after its figure: a month, or a year.</summary>
    public static string PerUnit(CommitmentUnit unit) => unit == CommitmentUnit.Yearly ? "a year" : "a month";

    /// <summary>A note as a single line, cut short where it is long.</summary>
    /// <param name="nameAccounts">Whether it says which account it belongs to.</param>
    public static string NoteLine(ReportNote note, bool nameAccounts)
    {
        // A line at a time, so a note written over several lines reads as one
        var preview = note.Text.ReplaceLineEndings(" ").Truncate(NotePreviewLength);
        return nameAccounts ? $"{note.AccountName}: {preview}" : preview;
    }

    /// <summary>A change with a sign on both sides, since its direction is the point of it.</summary>
    public static string Signed(decimal change) => change switch
    {
        > 0 => $"+{change:C}",
        < 0 => $"−{Math.Abs(change):C}",
        _ => "No change"
    };

    // What is actually billed, such as £120.00 yearly
    private static string Billed(CommitmentRate rate, PaymentOccurrence occurrence)
        => $"{rate.Amount:C} {occurrence.ToDisplayName().ToLowerInvariant()}";
}
