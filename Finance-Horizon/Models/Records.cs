using Finance_Horizon.Models.ViewModels.Snapshots;

namespace Finance_Horizon.Models;

/// <summary>
/// A single navigation entry, rendered by the top bar and the side rail.
/// </summary>
/// <param name="Label">The text shown to the user.</param>
/// <param name="Icon">A Bootstrap Icons class, for example <c>bi bi-gear</c>.</param>
/// <param name="Page">The Razor page to link to. Null for an entry that leaves the application.</param>
/// <param name="Href">An absolute URL, used only where <paramref name="Page"/> is null.</param>
/// <remarks>
/// A page path rather than a URL, so active state is decided by comparing route values instead of
/// matching strings against the request path.
/// </remarks>
public record NavLink(string Label, string Icon, string? Page = null, string? Href = null);


public record SnapshotSettings(ushort SnapshotDay, bool OffsetSnapshotMonth);

public record SnapshotKey(string? AccountId, ushort? Year, ushort? Month)
{
    public static SnapshotKey? None => null;
    public static SnapshotKey AccountFilter(string accountId) 
        => new SnapshotKey(accountId, null, null);
    public static SnapshotKey YearFilter(ushort year) 
        => new SnapshotKey(null, year, null);
    public static SnapshotKey MonthFilter(ushort month) 
        => new SnapshotKey(null, null, month);
    
    public static SnapshotKey DateFilter(ushort year, ushort month) 
        => new SnapshotKey(null, year, month);
    
    public static SnapshotKey All(string accountId, ushort year, ushort month) 
        => new SnapshotKey(accountId, year, month);
    
    public bool HasAccountId => AccountId != null;
    public bool HasYear => Year != null;
    public bool HasMonth => Month != null;
    public bool HasDate => HasYear && HasMonth;
    public bool IsComplete => HasAccountId && HasDate;
}

public record SnapshotLedgerMonth(ushort Month, IReadOnlyList<SnapshotLedgerViewModel> Snapshots)
{
    public static SnapshotLedgerMonth Empty(ushort month) => new(month, []);
}

public record SnapshotLedgerYear(ushort Year, IReadOnlyList<SnapshotLedgerMonth> Months)
{
    public static SnapshotLedgerYear Empty(ushort year) => new(year, []);
}