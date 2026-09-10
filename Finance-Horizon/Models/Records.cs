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
