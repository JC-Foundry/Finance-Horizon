namespace Finance_Horizon.Enums.Verdicts;

/// <summary>What a dimension is judged on.</summary>
public enum DimensionMeasure
{
    /// <summary>Which way its subject is heading, from direction and comparison signals.</summary>
    Direction,

    /// <summary>How much its subject swings, from steadiness: rising is swinging more, and falling is steadier.</summary>
    Steadiness,

    /// <summary>
    /// Whether its subject has crept one way across years, from drift: rising is drifting up, and falling is drifting
    /// down.
    /// </summary>
    Drift,

    /// <summary>
    /// Whether its subject held one level or moved to another, from sharp change: rising is stepping up, falling is
    /// stepping down, and flat is holding one level.
    /// </summary>
    /// <remarks>
    /// Flat is the good news here rather than the middle of two extremes, since the question is whether the ground
    /// moved at all and not which way it went.
    /// </remarks>
    Settledness,

    /// <summary>
    /// Where its subject stands rather than which way it is heading: rising is below zero throughout, and falling is
    /// never below it.
    /// </summary>
    /// <remarks>
    /// Rising being the unwelcome end keeps every measure the same shape, so the tally and the good news a dimension
    /// declares read alike whatever it is judged on.
    /// </remarks>
    Level
}
