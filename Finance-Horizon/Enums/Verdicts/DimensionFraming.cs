namespace Finance_Horizon.Enums.Verdicts;

/// <summary>
/// How a question's short answer describes what one of its subjects did.
/// </summary>
/// <remarks>
/// A dimension's result is the same fact whatever asked for it, so describing the subject rather than answering the
/// question made nine questions print the same three sentences. Seven cards held not one sentence that did not also
/// appear on another. The framing says which of the findings already behind the result the sentence should speak from,
/// so the same savings result reads one way for a question about last year and another for one about momentum.
/// <para>
/// A framing never changes what was concluded. Where the finding it wants cannot be read, the sentence falls back to
/// <see cref="Direction"/> rather than saying something the data does not support.
/// </para>
/// </remarks>
public enum DimensionFraming
{
    /// <summary>Which way the subject is heading, with the movement a month behind it.</summary>
    Direction,

    /// <summary>Against the same stretch of months immediately before it.</summary>
    AgainstPrevious,

    /// <summary>Against the same months a year earlier.</summary>
    AgainstLastYear,

    /// <summary>How fast it is moving now against how fast it was moving.</summary>
    Pace,

    /// <summary>Where it is heading over the months ahead.</summary>
    Projection,

    /// <summary>Whether a recent change is still there once the month-to-month noise is smoothed out.</summary>
    Persistence
}
