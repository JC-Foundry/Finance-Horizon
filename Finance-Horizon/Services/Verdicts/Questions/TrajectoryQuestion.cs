using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// What one account type's long run looks like: whether it has crept one way across the years, or moved once and held.
/// </summary>
/// <remarks>
/// One question per type, since the three mean different things and a reading combining them would have to make one
/// sentence out of savings, float and obligation. That is the rule the whole of Reports and Analysis rests on.
/// <para>
/// The three differ only in their subject and their words, so everything else is settled here: the dimension, the way
/// the readings are chosen, and that a step is read alongside rather than voted. Each subclass declares an id and four
/// readings.
/// </para>
/// </remarks>
public abstract class TrajectoryQuestion : VerdictQuestion
{
    /// <summary>
    /// A step is read alongside and never votes, since a step is not a creep. It is what lets reading 3 say that what
    /// looks like a long rise was one change on a date.
    /// </summary>
    private static readonly IReadOnlyList<string> Caveats = [SignalIdDictionary.SharpChange];

    private VerdictDimension? _dimension;

    protected TrajectoryQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    /// <summary>The account type this question reads.</summary>
    protected abstract SignalSubject Subject { get; }

    /// <summary>Where it has crept upward year on year.</summary>
    protected abstract VerdictReading CreptUp { get; }

    /// <summary>Where it has crept downward year on year.</summary>
    protected abstract VerdictReading CreptDown { get; }

    /// <summary>Where it has not crept, but moved to a new level at some point and held it.</summary>
    protected abstract VerdictReading Stepped { get; }

    /// <summary>Where it has neither crept nor stepped.</summary>
    protected abstract VerdictReading Holding { get; }

    // Held rather than rebuilt, since the results are looked up by the same instance the dimensions were declared with
    private VerdictDimension Dimension
        => _dimension ??= QuestionDimensions.Drift(Subject, DimensionRole.Lead, Caveats) with { IsRequired = true };

    protected override IReadOnlyList<VerdictDimension> Dimensions => [Dimension];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var result = results[Dimension];

        return DirectionOf(result) switch
        {
            TrendDirection.Rising => CreptUp,
            TrendDirection.Falling => CreptDown,
            // Nothing crept, so the question turns on whether the level moved instead
            TrendDirection.Flat => HasStepped(result) ? Stepped : Holding,
            _ => null
        };
    }

    private static bool HasStepped(DimensionResult result)
        => ClearConclusion(result, SignalIdDictionary.SharpChange)
            is SignalConclusion.SteppedUp or SignalConclusion.SteppedDown;
}
