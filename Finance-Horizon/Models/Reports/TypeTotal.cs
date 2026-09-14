namespace Finance_Horizon.Models.Reports;

/// <summary>
/// The total of one type's accounts for each month, and what each total holds.
/// </summary>
/// <param name="Totals">
/// Each month's recorded figures, added up. A month is absent only where none of the accounts was recorded for it.
/// </param>
/// <param name="Coverage">For each month in <paramref name="Totals"/>, how many of its counted accounts were recorded.</param>
/// <param name="Starts">Where each account starts counting: the month of its first recorded snapshot.</param>
public sealed record TypeTotal(
    MonthlySeries Totals,
    IReadOnlyDictionary<DateTime, TotalCoverage> Coverage,
    IReadOnlyList<AccountStart> Starts);

/// <summary>How many of the accounts counting towards a month's total were recorded for it.</summary>
public sealed record TotalCoverage(int Recorded, int Counted)
{
    public string Display => Counted == 1 ? "1 of 1 account" : $"{Recorded} of {Counted} accounts";
}

/// <summary>Where an account starts counting towards its type's total.</summary>
/// <param name="Month">The first day of the month of the account's first recorded snapshot.</param>
public sealed record AccountStart(string AccountId, string AccountName, DateTime Month);

/// <summary>A snapshot note, with the name of the account it was recorded against.</summary>
public sealed record ReportNote(string AccountName, string Text);
