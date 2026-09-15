using FH.Data.Enums;
using Finance_Horizon.Enums;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// Operations over recurring payments, shared by every report about what is committed.
/// </summary>
/// <remarks>
/// Pure, like <see cref="PositionAnalysis"/>: data in and data out. A payment's cost is a step series, since a price holds
/// until the day it changes rather than drifting between months.
/// </remarks>
public static class CommitmentAnalysis
{
    private const int MonthsInYear = 12;

    /// <summary>
    /// A price as billed, as its equivalent over a month or a year.
    /// </summary>
    /// <remarks>
    /// Yearly is what the price costs over a year: £10 a month is £120 a year. Monthly is a twelfth of that, so £50 a year
    /// is £4.17 a month.
    /// </remarks>
    public static decimal Equivalent(decimal amount, PaymentOccurrence occurrence, CommitmentUnit unit)
    {
        var yearly = amount * occurrence.TimesPerYear();
        return unit == CommitmentUnit.Yearly ? yearly : yearly / MonthsInYear;
    }

    /// <summary>
    /// The payments a report shows: narrowed to the chosen accounts and the chosen payments where any were chosen, and
    /// without cancelled payments where they are not wanted.
    /// </summary>
    public static IReadOnlyList<CommitmentPayment> SelectPayments(CommitmentsData data, ReportFilter filter,
        bool includeCancelled)
        => data.Payments
            .Where(p => (filter.AccountIds.Count == 0 || (p.AccountId is { } accountId && filter.AccountIds.Contains(accountId)))
                        && (filter.PaymentIds.Count == 0 || filter.PaymentIds.Contains(p.Id))
                        && (includeCancelled || !p.IsCancelled))
            .ToList()
            .AsReadOnly();

    /// <summary>The price a payment was billed at on a day, or null where none applied.</summary>
    public static CommitmentRate? RateOn(CommitmentPayment payment, DateTime day)
    {
        var date = day.Date;
        return payment.Rates.FirstOrDefault(r => r.From <= date && (r.To is null || date <= r.To));
    }

    /// <summary>
    /// The price a payment stands at on a day: the one running, or the first to start after it where none is, or the
    /// last where every price has ended. Null only for a payment with no prices at all.
    /// </summary>
    public static CommitmentRate? RateAsItStands(CommitmentPayment payment, DateTime day)
        => RateOn(payment, day)
           ?? payment.Rates.FirstOrDefault(r => r.From > day.Date)
           ?? payment.Rates.LastOrDefault();

    /// <summary>
    /// What a payment costs across a month, as its monthly equivalent pro-rated by the days each price applied.
    /// </summary>
    /// <remarks>
    /// A payment that starts, stops or changes price part way through the month counts for the days each applied: ten days
    /// at £10 and twenty at £12 is £11.33 for a thirty day month. Nothing where it did not run at all.
    /// </remarks>
    public static decimal MonthlyCost(CommitmentPayment payment, DateTime month)
    {
        var timeline = Timeline(payment, CommitmentUnit.Monthly);
        var first = new DateTime(month.Year, month.Month, 1);
        var days = DateTime.DaysInMonth(month.Year, month.Month);

        var total = 0m;
        for (var day = 0; day < days; day++)
            total += timeline.ValueOn(first.AddDays(day)) ?? 0;

        return total / days;
    }

    /// <summary>
    /// What a payment costs over time, as its equivalent in the unit asked for.
    /// </summary>
    /// <remarks>
    /// Deleting a payment is cancelling it, so it costs nothing from the day it was deleted. That is also why a payment
    /// cancelled today no longer appears in today's breakdown.
    /// </remarks>
    public static StepSeries Timeline(CommitmentPayment payment, CommitmentUnit unit)
    {
        var lastDay = payment.CancelledOn?.AddDays(-1);
        var steps = new List<Step>();

        foreach (var rate in payment.Rates)
        {
            var to = rate.To;

            if (lastDay is { } last)
            {
                if (rate.From > last)
                    continue;

                if (to is null || to > last)
                    to = last;
            }

            steps.Add(new Step(rate.From, to, Equivalent(rate.Amount, payment.Occurrence, unit)));
        }

        return new StepSeries(steps);
    }

    /// <summary>
    /// Each series' value on every day any of them changes within the range, and on the range's first and last day, so
    /// layers stacked on one another line up.
    /// </summary>
    /// <returns>For each series in the order given, its value on each of those days, oldest first.</returns>
    /// <remarks>
    /// A day a series has no value is zero rather than a gap: a payment that is not running costs nothing, and a stack needs
    /// every layer to have a value wherever any layer does.
    /// </remarks>
    public static IReadOnlyList<IReadOnlyList<KeyValuePair<DateTime, decimal>>> AlignChanges(
        IReadOnlyList<StepSeries> series, DateTime from, DateTime to)
    {
        var first = from.Date;
        var last = to.Date;

        var days = series
            .SelectMany(s => s.ChangeDays)
            .Where(day => day > first && day < last)
            .Append(first)
            .Append(last)
            .Distinct()
            .Order()
            .ToList();

        return series
            .Select(IReadOnlyList<KeyValuePair<DateTime, decimal>> (s) => days
                .Select(day => new KeyValuePair<DateTime, decimal>(day, s.ValueOn(day) ?? 0))
                .ToList()
                .AsReadOnly())
            .ToList()
            .AsReadOnly();
    }
}
