namespace Finance_Horizon.Enums.Verdicts;

/// <summary>One of the parts a finding's confidence is made of.</summary>
public enum ConfidenceComponent
{
    /// <summary>How much of what the signal could have had was recorded.</summary>
    Coverage,

    /// <summary>Whether there was enough history for the method.</summary>
    Length,

    /// <summary>How current the figures are.</summary>
    Freshness,

    /// <summary>Whether the same accounts were being tracked across everything the finding compares.</summary>
    Comparability,

    /// <summary>How far past the line between two conclusions the finding sits.</summary>
    Clarity
}
