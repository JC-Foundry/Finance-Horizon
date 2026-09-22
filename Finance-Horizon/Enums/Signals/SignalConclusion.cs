namespace Finance_Horizon.Enums.Signals;

/// <summary>What a signal concluded, from the fixed set its kind can reach, or that there was not enough to say.</summary>
/// <remarks>
/// Neutral throughout: rising is not good news and falling is not bad, since that depends on the subject and on the
/// question being asked.
/// </remarks>
public enum SignalConclusion
{
    /// <summary>Too little was recorded to conclude anything.</summary>
    NotEnoughToSay,

    Rising,
    Flat,
    Falling,

    Higher,
    AboutTheSame,
    Lower,

    Steadier,
    AsSteady,
    SwingingMore,

    NoUnusualMonths,
    SomeUnusualMonths,

    DriftingUp,
    NoDrift,
    DriftingDown,

    SteppedUp,
    NoStep,
    SteppedDown,

    AlwaysBelowZero,
    SometimesBelowZero,
    NeverBelowZero
}

public static class SignalConclusionExtensions
{
    /// <summary>
    /// Whether a signal of the given kind can reach the conclusion. Every kind can find there is not enough to say.
    /// </summary>
    public static bool BelongsTo(this SignalConclusion conclusion, SignalKind kind) => conclusion switch
    {
        SignalConclusion.NotEnoughToSay => true,
        SignalConclusion.Rising or SignalConclusion.Flat or SignalConclusion.Falling
            => kind == SignalKind.Direction,
        SignalConclusion.Higher or SignalConclusion.AboutTheSame or SignalConclusion.Lower
            => kind == SignalKind.Comparison,
        SignalConclusion.Steadier or SignalConclusion.AsSteady or SignalConclusion.SwingingMore
            => kind == SignalKind.Steadiness,
        SignalConclusion.NoUnusualMonths or SignalConclusion.SomeUnusualMonths
            => kind == SignalKind.UnusualMonths,
        SignalConclusion.DriftingUp or SignalConclusion.NoDrift or SignalConclusion.DriftingDown
            => kind == SignalKind.Drift,
        SignalConclusion.SteppedUp or SignalConclusion.NoStep or SignalConclusion.SteppedDown
            => kind == SignalKind.SharpChange,
        SignalConclusion.AlwaysBelowZero or SignalConclusion.SometimesBelowZero
            or SignalConclusion.NeverBelowZero
            => kind == SignalKind.Level,
        _ => false
    };
}
