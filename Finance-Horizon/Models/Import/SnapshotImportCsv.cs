using System.Globalization;
using CsvHelper.Configuration;

namespace Finance_Horizon.Models.Import;

/// <summary>
/// How an import file is read and written.
/// </summary>
/// <remarks>
/// Invariant culture governs the file itself, which fixes the separator as a comma whatever the machine is
/// set to. That is deliberately not the culture the figures inside are read in: a value is money, and money
/// is read the way the rest of the application writes it.
/// </remarks>
internal static class SnapshotImportCsv
{
    public const string FileExtension = ".csv";
    public const string ContentType = "text/csv";

    public static CsvConfiguration Writing { get; } = new(CultureInfo.InvariantCulture);

    public static CsvConfiguration Reading { get; } = new(CultureInfo.InvariantCulture)
    {
        // A file comes back from a spreadsheet, so it is met on its own terms: a column that has been
        // removed is not an error, nor is one that has been added, nor is padding around a value.
        MissingFieldFound = null,
        HeaderValidated = null,
        TrimOptions = TrimOptions.Trim
    };
}
