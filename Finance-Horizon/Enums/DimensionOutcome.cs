namespace Finance_Horizon.Enums;

/// <summary>What one of a question's dimensions came to.</summary>
public enum DimensionOutcome
{
    /// <summary>The user has none of the subject, which is not the same as not knowing about it.</summary>
    Absent,

    /// <summary>Too little could count to say which way it is heading.</summary>
    NotEnoughToSay,

    /// <summary>Enough counted, but no direction carried it.</summary>
    Mixed,

    Rising,
    Flat,
    Falling
}
