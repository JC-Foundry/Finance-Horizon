namespace Finance_Horizon.Enums.Signals;

/// <summary>What sort of conclusion a signal reaches, which decides the conclusions it can reach.</summary>
public enum SignalKind
{
    /// <summary>Which way something is heading: rising, flat or falling.</summary>
    Direction,

    /// <summary>How a stretch of months compares with an earlier one: higher, about the same or lower.</summary>
    Comparison,

    /// <summary>Whether something swings more or less than it did: steadier, as steady or swinging more.</summary>
    Steadiness,

    /// <summary>Whether any month moved out of the ordinary.</summary>
    UnusualMonths,

    /// <summary>
    /// Whether something has crept one way across years: drifting up, holding or drifting down.
    /// </summary>
    /// <remarks>
    /// Kept apart from <see cref="Direction"/> because the two answer different questions. A direction asks how far a
    /// figure moved against how much it usually swings, so a creep smaller than the swing reads as flat however long it
    /// runs. Drift asks whether the months consistently point one way, which a creep does and a wander does not.
    /// </remarks>
    Drift,

    /// <summary>Whether something stepped to a new level: stepped up, no step, or stepped down.</summary>
    /// <remarks>
    /// A step is not an unusual month. An unusual month is a spike that reverts; a step is a move to a level the figure
    /// then keeps. Nothing else in the application tells those apart.
    /// </remarks>
    SharpChange,

    /// <summary>Where a figure stands rather than which way it is heading.</summary>
    Level
}
