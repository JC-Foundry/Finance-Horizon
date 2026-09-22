namespace Finance_Horizon.Enums.Signals;

/// <summary>What a finding's figure measures across.</summary>
public enum SignalChangeUnit
{
    /// <summary>A month, such as an average monthly movement or how much a figure usually swings.</summary>
    PerMonth,

    /// <summary>The gap between the averages of two stretches of months.</summary>
    BetweenAverages,

    /// <summary>The whole horizon, such as where a projection ends up against where it starts.</summary>
    OverHorizon,

    /// <summary>A year, such as how fast a figure is creeping across several of them.</summary>
    PerYear
}
