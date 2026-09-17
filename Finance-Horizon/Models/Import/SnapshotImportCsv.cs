using System.Globalization;
using System.Text;
using CsvHelper;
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

    /// <summary>Writes lines out as a file's text, header first.</summary>
    /// <remarks>
    /// Shared by the file to fill in and the copy of what is recorded, so the two can never drift apart in layout.
    /// </remarks>
    public static async Task<string> Write(IEnumerable<SnapshotImport> rows)
    {
        var writer = new StringWriter();

        // The writer is closed before the text is read, because that is what flushes it
        await using (var csv = new CsvWriter(writer, Writing))
            await csv.WriteRecordsAsync(rows);

        return writer.ToString();
    }

    /// <summary>A file's text as the bytes a download sends.</summary>
    /// <remarks>
    /// With a byte order mark, so a spreadsheet reads it as UTF-8 rather than guessing and mangling any accented
    /// character in an account name.
    /// </remarks>
    public static byte[] ToDownload(string csv)
        => Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv))
            .ToArray();
}
