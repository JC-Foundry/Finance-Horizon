using Finance_Horizon.Helpers;

namespace Finance_Horizon.Models.Reports;

/// <summary>A page of reports: an entry in the Reports rail, and the reports it shows.</summary>
/// <param name="Page">The Razor page, or null where the page is not built yet, which draws its rail entry disabled.</param>
/// <param name="ReportIds">The reports the page shows, in order.</param>
public sealed record ReportPage(string Title, string Icon, string? Page, IReadOnlyList<string> ReportIds);

/// <summary>Every page of reports, in the order the rail lists them.</summary>
/// <remarks>
/// The Overview is not among them. It lists the pages rather than being one, and the rail puts it first.
/// </remarks>
public static class ReportPages
{
    public static ReportPage Accounts { get; } = new("Accounts", "bi bi-wallet2", NavHelper.ReportsAccountsPage,
        [ReportIdDictionary.AccountValue, ReportIdDictionary.AccountComparison, ReportIdDictionary.RollingAverage]);

    public static ReportPage Movement { get; } = new("Movement", "bi bi-bar-chart", NavHelper.ReportsMovementPage,
        [ReportIdDictionary.Movement, ReportIdDictionary.YearOnYear, ReportIdDictionary.UnusualMovements]);

    public static ReportPage RecurringPayments { get; } = new("Recurring Payments", "bi bi-arrow-repeat",
        NavHelper.ReportsRecurringPaymentsPage,
        [ReportIdDictionary.RecurringPaymentCost, ReportIdDictionary.RecurringPaymentBreakdown]);

    public static ReportPage Projections { get; } = new("Projections", "bi bi-binoculars",
        NavHelper.ReportsProjectionsPage,
        [ReportIdDictionary.Projection]);

    /// <summary>After the pages above, since static initialisers run in the order they are written.</summary>
    public static IReadOnlyList<ReportPage> All { get; } = [Accounts, Movement, RecurringPayments, Projections];
}
