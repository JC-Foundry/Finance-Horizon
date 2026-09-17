namespace Finance_Horizon.Enums.Verdicts;

/// <summary>
/// Whether a reading is good news, bad news or neither, for the question it answers.
/// </summary>
/// <remarks>
/// Declared by each reading rather than worked out from its dimensions, because the same directions mean different things
/// to different questions. Savings falling is bad news for whether wealth is accumulating and no news at all for whether a
/// recent change is a trend or a blip.
/// <para>
/// A question that does not ask whether things are going well leaves every reading neutral. Trend or blip and sustainable
/// trajectory both do: a figure falling and set to keep falling is set to continue, which is neither good nor bad.
/// </para>
/// </remarks>
public enum VerdictSentiment
{
    /// <summary>Neither good nor bad news, or too mixed to be either.</summary>
    Neutral,

    Good,
    Bad
}
