namespace Finance_Horizon.Enums.Verdicts;

/// <summary>Whether a recent change in a subject holds up, and where it does not, why.</summary>
public enum RecentPersistence
{
    /// <summary>Nothing moved clearly enough lately to be a change at all.</summary>
    NoChange,

    /// <summary>The change survives smoothing, the months bear it out, and no one month carries it.</summary>
    Holds,

    /// <summary>Smoothed, the change is not there.</summary>
    FadesWhenSmoothed,

    /// <summary>The months one by one clearly go another way.</summary>
    UnevenMonths,

    /// <summary>A month that stood out falls within the change.</summary>
    RestsOnOneMonth
}
