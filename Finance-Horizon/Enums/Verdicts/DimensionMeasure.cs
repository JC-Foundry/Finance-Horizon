namespace Finance_Horizon.Enums.Verdicts;

/// <summary>What a dimension is judged on.</summary>
public enum DimensionMeasure
{
    /// <summary>Which way its subject is heading, from direction and comparison signals.</summary>
    Direction,

    /// <summary>How much its subject swings, from steadiness: rising is swinging more, and falling is steadier.</summary>
    Steadiness
}
