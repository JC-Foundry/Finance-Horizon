using FH.Data.Enums;

namespace Finance_Horizon.Models.Reports;

/// <summary>
/// Every recurring payment and what it has cost over time, as reports read it.
/// </summary>
/// <param name="Payments">Every payment, cancelled ones included, ordered by name.</param>
public sealed record CommitmentsData(IReadOnlyList<CommitmentPayment> Payments);

/// <summary>A recurring payment and its prices.</summary>
/// <param name="AccountId">The account it is paid from, or null where it is linked to none.</param>
/// <param name="AccountName">That account's name, or null where it is linked to none.</param>
/// <param name="CancelledOn">
/// The day it was deleted, in local time, or null where it is still running. Deleting a payment is cancelling it, so it
/// costs nothing from this day, even where it really ended earlier.
/// </param>
/// <param name="Rates">Its prices, oldest first, each as billed per occurrence.</param>
public sealed record CommitmentPayment(
    string Id,
    string Name,
    PaymentOccurrence Occurrence,
    string? AccountId,
    string? AccountName,
    DateTime? CancelledOn,
    IReadOnlyList<CommitmentRate> Rates)
{
    public bool IsCancelled => CancelledOn.HasValue;
}

/// <summary>A price, from the first day it applied to the last.</summary>
/// <param name="From">The first day the price applied.</param>
/// <param name="To">The last day it applied, or null where it has no end.</param>
/// <param name="Amount">What is billed each time.</param>
public sealed record CommitmentRate(DateTime From, DateTime? To, decimal Amount);
