namespace Finance_Horizon.Models.Verdicts;

/// <summary>
/// Every signal's id: a fixed slug.
/// </summary>
/// <remarks>
/// Fixed strings, as report ids are, so a question can name the signals it draws on without a lookup.
/// </remarks>
public static class SignalIdDictionary
{
    /// <summary>The last few months' average against the same number of months before them.</summary>
    public const string PeriodComparison = "period-comparison";

    /// <summary>The last few months' average against the same months a year earlier.</summary>
    public const string SameMonthsLastYear = "same-months-last-year";

    /// <summary>The average monthly movement against how much it usually swings.</summary>
    public const string Direction = "direction";

    /// <summary>The same judgement as direction, made on the rolling average.</summary>
    public const string SmoothedDirection = "smoothed-direction";

    /// <summary>How many months rose and how many fell.</summary>
    public const string MonthlyMovement = "monthly-movement";

    /// <summary>What recurring payments cost now against a few months ago.</summary>
    public const string CommitmentCost = "commitment-cost";

    /// <summary>Where the projection ends against where it starts.</summary>
    public const string ProjectedDirection = "projected-direction";

    /// <summary>How much a figure swings now against a year earlier.</summary>
    public const string Steadiness = "steadiness";

    /// <summary>Months that moved out of the ordinary.</summary>
    public const string UnusualMonths = "unusual-months";
}
