namespace Finance_Horizon.Enums.Signals;

/// <summary>Why an account was left out of a finding.</summary>
public enum SignalExclusionReason
{
    /// <summary>Closed, and so left out of everything, as every report leaves it out.</summary>
    Closed,

    /// <summary>Nothing has ever been recorded for it.</summary>
    NothingRecorded,

    /// <summary>Its first snapshot is after the months looked at.</summary>
    StartedLater,

    /// <summary>Nothing was recorded for it in the months looked at.</summary>
    NotRecordedInWindow
}
