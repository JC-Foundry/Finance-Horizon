namespace FH.Data.Models;

/// <summary>
/// The two preferences that decide which month the application is asking for.
/// </summary>
/// <remarks>
/// Read out of <see cref="ApplicationSettings"/> so the snapshot window can be worked out without carrying
/// the whole settings record around, and so a background job and a page settle on it the same way.
/// </remarks>
/// <param name="SnapshotDay">The day of the month a window opens on, clamped to shorter months.</param>
/// <param name="OffsetSnapshotMonth">Whether the window records the month before the one it opened in.</param>
public record SnapshotSettings(ushort SnapshotDay, bool OffsetSnapshotMonth);


public record CreatePanel(PanelKey Key, PanelTarget Target, PanelSpan Span = PanelSpan.Auto, string? Options = null);

public record PanelKey(ushort Row, ushort Column);

public record PanelTarget(PanelKind Kind, string? Id)
{
    public static PanelTarget Report(string reportId) => new(PanelKind.Report, reportId);
    
    public static PanelTarget Verdict(string questionId) => new(PanelKind.Verdict, questionId);
    public static PanelTarget Trend() => new(PanelKind.Trend, null);
}
