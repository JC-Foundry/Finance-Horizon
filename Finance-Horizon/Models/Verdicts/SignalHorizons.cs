namespace Finance_Horizon.Models.Verdicts;

/// <summary>The horizons signals look back over, in months.</summary>
public static class SignalHorizons
{
    /// <summary>Three, six and twelve months.</summary>
    public static IReadOnlyList<int> All { get; } = [3, 6, 12];

    /// <summary>Three and six months, for a signal whose twelve months another signal already measures.</summary>
    public static IReadOnlyList<int> ThreeAndSix { get; } = [3, 6];

    /// <summary>Six and twelve months, for a signal three months cannot say enough about.</summary>
    public static IReadOnlyList<int> SixAndTwelve { get; } = [6, 12];

    /// <summary>Twelve months only.</summary>
    public static IReadOnlyList<int> Year { get; } = [12];
}
