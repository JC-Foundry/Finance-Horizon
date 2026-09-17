namespace Finance_Horizon.Enums.Verdicts;

/// <summary>How far a question could be answered.</summary>
public enum VerdictOutcome
{
    /// <summary>Every lead dimension reached a direction, and together they came to a named reading.</summary>
    Answered,

    /// <summary>Some lead dimensions reached a direction and others could not be judged.</summary>
    PartlyAnswered,

    /// <summary>What could be judged came to no clear reading.</summary>
    Mixed,

    /// <summary>No lead dimension could be judged.</summary>
    NotEnoughToSay,

    /// <summary>The user has nothing the question could be answered from, such as no savings for a question about them.</summary>
    NotApplicable
}
