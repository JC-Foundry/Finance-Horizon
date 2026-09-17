namespace Finance_Horizon.Enums.Verdicts;

/// <summary>How sure a dimension's result is, as an answer puts it into words.</summary>
/// <remarks>Words rather than a percentage, which would read as a probability.</remarks>
public enum ConfidenceLevel
{
    FairlyConfident,
    Confident
}
