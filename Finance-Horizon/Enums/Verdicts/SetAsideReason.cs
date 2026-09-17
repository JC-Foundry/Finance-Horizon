namespace Finance_Horizon.Enums.Verdicts;

/// <summary>Why a finding could not vote on which way a dimension is heading.</summary>
/// <remarks>
/// Never because a finding sits close to its line: that is not a lack of anything, so such a finding still votes, for as
/// little as its clarity allows.
/// </remarks>
public enum SetAsideReason
{
    /// <summary>The signal itself found there was not enough to say.</summary>
    NotEnoughToSay,

    /// <summary>It reached a conclusion, but on too little: too many gaps, too little history, or figures out of date.</summary>
    TooLittleData
}
