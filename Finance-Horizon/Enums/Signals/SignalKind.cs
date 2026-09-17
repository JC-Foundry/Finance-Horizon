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
    UnusualMonths
}
