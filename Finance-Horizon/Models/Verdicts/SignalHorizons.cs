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

    /// <summary>Five years only, for a signal that reads the long run as a whole.</summary>
    public static IReadOnlyList<int> FiveYears { get; } = [60];

    /// <summary>
    /// Six months, as the size of the window a long run is read through rather than as how far back it looks.
    /// </summary>
    /// <remarks>
    /// <b>This is a window size, not a lookback.</b> A drift signal reads five years through a six month average, so the
    /// six says how the months are smoothed before they are set against one another, not how far back it looked.
    /// <para>
    /// Six alone, because a settled stretch can be as short as a year and a twelve month average over twelve months is
    /// a single point with nothing to compare.
    /// </para>
    /// <para>
    /// Carried in a finding's horizon regardless, because that is what the framework groups findings by. Sixty would put
    /// it in the long run, which never decides, so a dimension judged on drift would answer that there was not enough to
    /// say every time. At six it lands in the settled run.
    /// <see cref="Helpers.Verdicts.VerdictWording.HorizonOf"/> says what it means, so nothing reads it as a lookback.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<int> Windows { get; } = [6];
}
