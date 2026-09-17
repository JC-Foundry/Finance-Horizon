namespace Finance_Horizon.Enums.Reports;

/// <summary>What a report's filter can narrow it to.</summary>
/// <remarks>
/// Flags, since a report about recurring payments can narrow by the accounts they are linked to as well as by the
/// payments themselves.
/// </remarks>
[Flags]
public enum ReportSubject
{
    None = 0,
    Accounts = 1,
    RecurringPayments = 2
}
