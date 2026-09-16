using System.ComponentModel.DataAnnotations;
using FH.Data.Abstractions;
using JC.Core.Models;
using JC.Core.Models.Auditing;
using Microsoft.EntityFrameworkCore;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.

namespace FH.Data.Models;

/// <summary>
/// One panel on a user's dashboard: what it shows, and where it sits.
/// </summary>
/// <remarks>
/// <see cref="Row"/> and <see cref="Column"/> order panels, they do not place them. A row draws the panels it has,
/// in column order, across as many grid columns as their spans add up to, so a gap left by a deletion is harmless
/// and nothing is ever renumbered. A new column takes one past the highest in its row, so the numbers drift upward
/// over a long life, which costs nothing.
/// <para>
/// That is what lets the position be the key. Panels are never reordered, only retargeted or removed: moving a panel
/// means changing what two panels point at, which is an update to each. Renumbering columns to close the gaps would
/// make every deletion rewrite the rows after it, for no gain.
/// </para>
/// <para>
/// <b>Hard deleted, never soft.</b> A soft deleted panel would keep hold of its slot, so a new panel could not take
/// it and every read would have to filter the ghost out. The audit stamps are kept for when a layout was built and
/// last changed.
/// </para>
/// <para>
/// No index on <see cref="OwnerId"/>, unlike its neighbours: it leads the composite key, so the primary key already
/// serves every lookup the ownership filter makes. The entities with their own <c>Id</c> need one; this does not.
/// </para>
/// </remarks>
[PrimaryKey(nameof(OwnerId), nameof(Row), nameof(Column))]
public class DashboardPanel : AuditModel, IOwnership
{
    /// <summary>Which row the panel is in, lowest first. Gaps are ordinary.</summary>
    public ushort Row { get; set; }

    /// <summary>Where the panel sits within its row, lowest first. Gaps are ordinary.</summary>
    public ushort Column { get; set; }

    public PanelSpan Span { get; set; }

    public PanelKind Kind { get; set; }

    /// <summary>
    /// The report or question the panel shows, from the catalogue its <see cref="Kind"/> names. Null for a panel
    /// with no catalogue behind it.
    /// </summary>
    /// <remarks>
    /// Not a foreign key, and could not be: both catalogues are built from what is registered in code rather than
    /// from rows. A panel whose target no longer resolves is left out when the dashboard is drawn, rather than
    /// taking the page down with it.
    /// </remarks>
    [MaxLength(256)]
    public string? TargetId { get; set; }

    /// <summary>
    /// The choices frozen onto this panel, such as a range. Null where it takes the defaults, which is every panel
    /// for now.
    /// </summary>
    /// <remarks>
    /// Here from the start so that pinning a report to a particular range later is a change to the data rather than
    /// to the schema.
    /// </remarks>
    [MaxLength(2048)]
    public string? Options { get; set; }

    [Required]
    [MaxLength(255)]
    public string OwnerId { get; set; }

    public DashboardPanel()
    {
    }

    public DashboardPanel(CreatePanel panel, IUserInfo userInfo)
    {
        OwnerId = userInfo.UserId;
        Row = panel.Key.Row;
        Column = panel.Key.Column;
        
        Span = panel.Span;
        Kind = panel.Target.Kind;
        TargetId = panel.Target.Id;
        Options = panel.Options;
    }
}

/// <summary>How much of its row a panel takes.</summary>
public enum PanelSpan
{
    /// <summary>One column, sharing the row evenly with whatever else is in it.</summary>
    Auto,

    /// <summary>
    /// Two columns, for something that needs the width, such as a year of months.
    /// </summary>
    /// <remarks>A row holds three columns in all, so a wide panel leaves room for one ordinary one beside it.</remarks>
    Wide
}

public static class PanelSpanExtensions
{
    /// <summary>How many of a row's grid columns the span takes.</summary>
    public static int Columns(this PanelSpan span) => span == PanelSpan.Wide ? 2 : 1;
}

/// <summary>What kind of thing a panel shows, and so which catalogue its target comes from.</summary>
public enum PanelKind
{
    /// <summary>A report, drawn at its defaults with none of its filters.</summary>
    Report,

    /// <summary>One question's answer, as the Financial Verdicts page shows it.</summary>
    Verdict,

    /// <summary>
    /// Which way each kind of money is heading, as tiles.
    /// </summary>
    /// <remarks>Built outside the report catalogue, so it carries no target id.</remarks>
    Trend
}
