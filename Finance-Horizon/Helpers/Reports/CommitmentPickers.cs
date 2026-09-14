using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Reports;

/// <summary>
/// The pickers a report about recurring payments can be narrowed by.
/// </summary>
public static class CommitmentPickers
{
    /// <summary>
    /// The accounts payments are linked to. Choosing one narrows the report to the payments paid from it.
    /// </summary>
    public static ReportPicker Accounts(CommitmentsData data, ReportFilter filter)
    {
        var accounts = new Dictionary<string, string>();
        foreach (var payment in data.Payments)
            if (payment is { AccountId: { } id, AccountName: { } name })
                accounts[id] = name;

        var choices = accounts
            .Select(a => new ReportChoice(a.Key, a.Value))
            .OrderBy(c => c.Label, StringComparer.CurrentCulture)
            .ToList()
            .AsReadOnly();

        return new ReportPicker("All accounts", choices, Chosen(choices, filter.AccountIds));
    }

    /// <summary>Every payment, cancelled ones marked as such.</summary>
    public static ReportPicker Payments(CommitmentsData data, ReportFilter filter)
    {
        var choices = data.Payments
            .Select(p => new ReportChoice(p.Id, p.IsCancelled ? $"{p.Name} (cancelled)" : p.Name))
            .ToList()
            .AsReadOnly();

        return new ReportPicker("All payments", choices, Chosen(choices, filter.PaymentIds))
        {
            Field = nameof(ReportFilterInput.Payments),
            Label = "Payments shown"
        };
    }

    private static IReadOnlyList<string> Chosen(IEnumerable<ReportChoice> choices, IReadOnlyList<string> chosenIds)
        => choices
            .Where(c => chosenIds.Contains(c.Value))
            .Select(c => c.Value)
            .ToList()
            .AsReadOnly();
}
