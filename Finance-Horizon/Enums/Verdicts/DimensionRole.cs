namespace Finance_Horizon.Enums.Verdicts;

/// <summary>How much a question needs one of its dimensions.</summary>
public enum DimensionRole
{
    /// <summary>The answer cannot be named without it, wherever the user has the subject at all.</summary>
    Lead,

    /// <summary>Adds a sentence, and can turn one reading into another, but its absence never stops an answer.</summary>
    Supporting
}
