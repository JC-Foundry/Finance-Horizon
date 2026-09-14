using FH.Data.Enums;
using FH.Data.Helpers;
using FH.Data.Models;

namespace Finance_Horizon.Models.Reports;

/// <summary>
/// Where every account stands, month by month, as reports read it.
/// </summary>
/// <param name="Accounts">Every account, closed ones included, ordered by type then name.</param>
/// <param name="Settings">The snapshot day and offset, which decide the month every range ends at.</param>
public sealed record PositionsData(IReadOnlyList<PositionAccount> Accounts, SnapshotSettings Settings)
{
    /// <summary>The month the application is asking for, which every range ends at.</summary>
    /// <remarks>
    /// Worked out on each read rather than stored, so it moves on when the window opens even while the data is cached.
    /// </remarks>
    public DateTime OpenWindow => DateHelper.GetSnapshotPeriod(Settings);
}

/// <summary>An account, and everything recorded against it.</summary>
/// <param name="IsClosed">
/// Kept rather than filtered out, since what a closed account means is decided by each report.
/// </param>
/// <param name="Snapshots">
/// The figure for each month recorded: a balance, or a credit card's clearing amount.
/// </param>
/// <param name="Notes">
/// The notes for each month, keyed by the first day of that month, oldest note first. A month with no notes is absent.
/// </param>
public sealed record PositionAccount(
    string Id,
    string Name,
    AccountType AccountType,
    bool IsClosed,
    DateTime? ClosedUtc,
    MonthlySeries Snapshots,
    IReadOnlyDictionary<DateTime, IReadOnlyList<string>> Notes);
