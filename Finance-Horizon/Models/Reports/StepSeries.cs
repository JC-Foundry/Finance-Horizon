namespace Finance_Horizon.Models.Reports;

/// <summary>
/// A value that holds from one day until it changes, such as what a recurring payment costs.
/// </summary>
/// <remarks>
/// Whole days, earliest step first. A day no step covers has no value, which for a payment means it was not running.
/// Read-only once built, so one can be shared between reports and between requests.
/// </remarks>
public sealed class StepSeries
{
    public StepSeries(IEnumerable<Step> steps)
    {
        Steps = steps.OrderBy(s => s.From).ToList().AsReadOnly();
    }

    public IReadOnlyList<Step> Steps { get; }

    /// <summary>The value on a day, or null where no step covers it.</summary>
    public decimal? ValueOn(DateTime day)
    {
        var date = day.Date;
        return Steps.FirstOrDefault(s => s.Covers(date))?.Value;
    }

    /// <summary>Every day the value starts, changes or stops.</summary>
    public IEnumerable<DateTime> ChangeDays
        => Steps.SelectMany(s => s.To is { } to ? [s.From, to.AddDays(1)] : new[] { s.From });
}

/// <summary>A value held from its first day to its last.</summary>
/// <param name="To">The last day it holds, or null where it has no end.</param>
public sealed record Step(DateTime From, DateTime? To, decimal Value)
{
    public bool Covers(DateTime day) => From <= day && (To is null || day <= To);
}
