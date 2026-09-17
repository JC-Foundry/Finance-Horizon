namespace Finance_Horizon.Enums.Verdicts;

/// <summary>How a subject's last few months compare with the year behind them.</summary>
public enum MomentumChange
{
    /// <summary>One of the two stretches could not be read, so there is nothing to compare.</summary>
    Unclear,

    /// <summary>Heading the same way over both, and where it moved, at a similar pace.</summary>
    Holding,

    /// <summary>Heading a different way lately.</summary>
    Turned,

    /// <summary>Heading the same way, faster lately.</summary>
    PickedUp,

    /// <summary>Heading the same way, more slowly lately.</summary>
    EasedOff
}
