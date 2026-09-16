namespace Finance_Horizon.Models.Verdicts;

/// <summary>The horizons signals look back over, in months.</summary>
public static class SignalHorizons
{
    /// <summary>Three, six and twelve months.</summary>
    public static IReadOnlyList<int> All { get; } = [3, 6, 12];

    /// <summary>Three and six months, for a signal whose twelve months another signal already measures.</summary>
    public static IReadOnlyList<int> ThreeAndSix { get; } = [3, 6];

    /// <summary>
    /// Three and six months, then two and three years, for a comparison that can reach back without comparing months
    /// with themselves.
    /// </summary>
    /// <remarks>
    /// Twelve is left out because the twelve months before the last twelve are the same months a year earlier, which
    /// <c>SameMonthsLastYear</c> already compares. That signal cannot itself reach further, since its earlier stretch is
    /// shifted by exactly one year and any horizon past twelve would overlap the stretch it is compared with. A
    /// comparison against the months immediately before has no such limit, so the long view is read here.
    /// </remarks>
    public static IReadOnlyList<int> ShortAndLongRun { get; } = [3, 6, 24, 36];

    /// <summary>Six and twelve months, for a signal three months cannot say enough about.</summary>
    public static IReadOnlyList<int> SixAndTwelve { get; } = [6, 12];

    /// <summary>Twelve months only.</summary>
    public static IReadOnlyList<int> Year { get; } = [12];
}
