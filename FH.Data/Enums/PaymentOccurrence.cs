namespace FH.Data.Enums;

/// <summary>How often a recurring payment is billed.</summary>
/// <remarks>
/// Numbered from one, so a payment with no frequency chosen is detectable. Stored as its number, so renumbering a member
/// changes what every stored payment means.
/// </remarks>
public enum PaymentOccurrence
{
    Daily = 1,
    Weekly = 2,
    Fortnightly = 3,
    Monthly = 4,
    Quarterly = 5,
    SixMonthly = 6,
    Yearly = 7
}

public static class PaymentOccurrenceExtensions
{
    /// <summary>
    /// How many times a year a payment is billed, which its yearly and monthly equivalents are worked out from.
    /// </summary>
    /// <remarks>
    /// A year counts 52 weeks and 365 days, as bills and people count them, rather than the true average of a little
    /// more. That slightly understates what a daily, weekly or fortnightly payment costs over a year.
    /// </remarks>
    public static int TimesPerYear(this PaymentOccurrence occurrence) => occurrence switch
    {
        PaymentOccurrence.Daily => 365,
        PaymentOccurrence.Weekly => 52,
        PaymentOccurrence.Fortnightly => 26,
        PaymentOccurrence.Monthly => 12,
        PaymentOccurrence.Quarterly => 4,
        PaymentOccurrence.SixMonthly => 2,
        PaymentOccurrence.Yearly => 1,
        _ => throw new ArgumentOutOfRangeException(nameof(occurrence), occurrence, "Not a payment frequency.")
    };
}
