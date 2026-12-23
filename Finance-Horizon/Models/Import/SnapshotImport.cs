using System.Globalization;
using CsvHelper;
using FH.Data.Models;
using FH.Data.Models.Snapshots;

namespace Finance_Horizon.Models.Import;

/// <summary>
/// One line of an import file: one account, in one month.
/// </summary>
/// <remarks>
/// Every field is a string, so a line that cannot be read is reported against its own row rather than
/// stopping the file being read at all. Turning each into a value is the caller's job, through the methods
/// below.
/// <para>
/// A file to fill in comes with everything but <see cref="Value"/> and <see cref="Note"/> filled in, which
/// are the only two a user types into. A copy of what is recorded comes with all of them, in the same layout,
/// so it can be imported as it is.
/// </para>
/// <para>
/// Every column is optional, so one removed in a spreadsheet is reported line by line rather than refusing the file.
/// </para>
/// </remarks>
[CsvRecord]
public partial class SnapshotImport
{
    /// <summary>
    /// How a recorded figure is written: two places, with no grouping or currency symbol.
    /// </summary>
    /// <remarks>Plain enough for a spreadsheet to read as a number, and for <see cref="TryGetValue"/> to read back.</remarks>
    private const string ValueFormat = "0.00";

    [CsvColumn(Optional = true)]
    public string? Year { get; set; }
    [CsvColumn(Optional = true)]
    public string? Month { get; set; }
    [CsvColumn(Optional = true)]
    public string? AccountId { get; set; }

    /// <summary>
    /// The account's name, so a person can tell one line from another.
    /// </summary>
    /// <remarks>
    /// Written for the reader and ignored on the way back in, since nobody sees an account id. Renaming it
    /// in a spreadsheet changes nothing: <see cref="AccountId"/> is what a line is matched on.
    /// </remarks>
    [CsvColumn(Optional = true)]
    public string? AccountName { get; set; }

    [CsvColumn(Optional = true)]
    public string? Value { get; set; }
    [CsvColumn(Optional = true)]
    public string? Note { get; set; }

    public SnapshotImport()
    {
    }

    public SnapshotImport(ushort year, ushort month, FinanceAccount account)
    {
        Year = year.ToString();
        Month = month.ToString();
        AccountId = account.Id;
        AccountName = account.Name;
    }

    /// <summary>A line holding what was recorded, for a copy of it.</summary>
    /// <param name="snapshot">A snapshot loaded with its account and its notes.</param>
    /// <remarks>
    /// A snapshot is recorded once, with at most one note, but nothing stops it holding more. Any there are share the
    /// one cell, a line apart, and come back in as a single note.
    /// </remarks>
    public SnapshotImport(SnapshotBase snapshot)
    {
        Year = snapshot.SnapshotYear.ToString();
        Month = snapshot.SnapshotMonth.ToString();
        AccountId = snapshot.AccountId;
        AccountName = snapshot.Account.Name;
        Value = snapshot.Value.ToString(ValueFormat, CultureInfo.CurrentCulture);
        Note = snapshot.Notes is { Count: > 0 } notes
            ? string.Join(Environment.NewLine, notes.Select(n => n.Note))
            : null;
    }

    /// <summary>
    /// Whether the line was left blank, which is how "I do not have this figure" is said.
    /// </summary>
    /// <remarks>
    /// Passed over without complaint. It is not an error, it is an answer.
    /// <para>
    /// Never a column in the file, since CsvHelper only maps properties that can be set.
    /// </para>
    /// </remarks>
    public bool IsBlank => string.IsNullOrWhiteSpace(Value);

    public bool TryGetYear(out ushort year)
        => ushort.TryParse(Year ?? string.Empty, out year);

    public bool TryGetMonth(out ushort month)
        => ushort.TryParse(Month ?? string.Empty, out month);

    public bool TryGetAccountId(out string accountId)
    {
        accountId = AccountId ?? string.Empty;
        return !string.IsNullOrWhiteSpace(accountId);
    }

    /// <summary>
    /// Reads the figure, in the culture the application runs in.
    /// </summary>
    /// <remarks>
    /// Currency rather than plain number, so a column a spreadsheet has formatted as money still reads:
    /// that covers a currency symbol, thousands separators, and the bracketed negative a spreadsheet writes
    /// for an accounting format.
    /// </remarks>
    public bool TryGetValue(out decimal value)
        => decimal.TryParse(Value ?? string.Empty, NumberStyles.Currency, CultureInfo.CurrentCulture, out value);

    public bool TryGetNote(out string note)
    {
        note = (Note ?? string.Empty).Trim();
        return !string.IsNullOrWhiteSpace(note);
    }
}

/// <summary>
/// A file offered for someone to fill in, and the range it ended up covering.
/// </summary>
/// <param name="Csv">The file's contents.</param>
/// <param name="Rows">
/// How many lines are waiting to be filled in. None means every month asked for is already recorded, which
/// is worth saying rather than handing back a file with nothing in it.
/// </param>
/// <param name="From">The first month covered.</param>
/// <param name="To">
/// The last month covered, which may be earlier than the one asked for: months from the open window onwards
/// belong to Record Snapshot.
/// </param>
public record SnapshotImportTemplate(string Csv, int Rows, DateTime From, DateTime To)
{
    public bool IsEmpty => Rows == 0;
}

/// <summary>A copy of what has been recorded, laid out as an import file.</summary>
/// <param name="Csv">The file's contents.</param>
/// <param name="Rows">How many snapshots it holds. None means there was nothing recorded to copy.</param>
public record SnapshotExport(string Csv, int Rows)
{
    public bool IsEmpty => Rows == 0;
}

/// <summary>What an import did, or what stopped it.</summary>
/// <param name="Imported">Snapshots created.</param>
/// <param name="Notes">Notes created alongside them.</param>
/// <param name="Skipped">
/// Lines passed over: left blank, or already recorded. Neither is a problem worth reporting as one.
/// </param>
/// <param name="PassedOver">Lines read without a problem that an import can never record, counted by why.</param>
/// <param name="Errors">
/// Lines that could not be used. Any at all and nothing is imported, so the file can be corrected and
/// offered again whole.
/// </param>
public record SnapshotImportResult(
    int Imported,
    int Notes,
    int Skipped,
    SnapshotImportPassedOver PassedOver,
    IReadOnlyList<SnapshotImportError> Errors)
{
    public bool HasErrors => Errors.Count > 0;
}

/// <summary>
/// Lines an import can never record, counted by why.
/// </summary>
/// <remarks>
/// Counted rather than refused. Each is a fact about the account or the month rather than a mistake in the file, and a
/// copy of what is recorded holds all three kinds: stopping the whole file for them would mean a copy could never be
/// imported.
/// </remarks>
/// <param name="ClosedAccounts">
/// Lines for an account that has been closed. Closing an account means forgetting it, so anything still wanted for one
/// is recorded by hand.
/// </param>
/// <param name="FromOpenWindow">Lines for the month Record Snapshot is asking for, or later.</param>
/// <param name="BeforeOpened">Lines for a month before the account was opened.</param>
public record SnapshotImportPassedOver(int ClosedAccounts, int FromOpenWindow, int BeforeOpened)
{
    public int Total => ClosedAccounts + FromOpenWindow + BeforeOpened;
}

/// <summary>A line that could not be used, numbered as the spreadsheet numbers it.</summary>
public record SnapshotImportError(int Row, string Message);
