namespace Finance_Horizon.Enums.Signals;

/// <summary>How much a signal's conclusions count for, before each finding's confidence scales it.</summary>
/// <remarks>
/// Fixed per signal by how directly it measures what it concludes. A comparison of two stretches of months loses nothing
/// and weighs most; anything read through an average, smoothing, a projection or a count of months gives something up and
/// weighs less. Each member's value is its weight.
/// </remarks>
public enum SignalWeight
{
    /// <summary>Adds colour or a caveat to a conclusion rather than counting towards one.</summary>
    None = 0,

    Low = 1,
    Medium = 2,
    High = 3
}
