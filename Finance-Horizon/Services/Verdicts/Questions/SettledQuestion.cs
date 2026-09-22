using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Whether one account type has held one level across the years, or moved to another and stayed there.
/// </summary>
/// <remarks>
/// <b>This is not the same question as whether things are more stable than they were.</b> That one sets how much the
/// months swing against the same months a year earlier, which is about how jumpy the record is. This asks whether the
/// ground moved. A figure can swing exactly as much as it always did around a level it moved to last year.
/// <para>
/// One question per type, and everything but the subject and the words is settled here.
/// </para>
/// </remarks>
public abstract class SettledQuestion : VerdictQuestion
{
    /// <summary>
    /// How much it swings and which months stood out are read alongside: the first tells a level that held but grew
    /// jumpy from one that held quietly, and the second is context for both.
    /// </summary>
    private static readonly IReadOnlyList<string> Caveats =
        [SignalIdDictionary.Steadiness, SignalIdDictionary.UnusualMonths];

    private VerdictDimension? _dimension;

    protected SettledQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    /// <summary>The account type this question reads.</summary>
    protected abstract SignalSubject Subject { get; }

    /// <summary>Where it moved up to a new level and held it.</summary>
    protected abstract VerdictReading MovedUp { get; }

    /// <summary>Where it moved down to a new level and held it.</summary>
    protected abstract VerdictReading MovedDown { get; }

    /// <summary>Where it held its level, but swings more than it did.</summary>
    protected abstract VerdictReading Jumpier { get; }

    /// <summary>Where it held its level quietly.</summary>
    protected abstract VerdictReading Settled { get; }

    private VerdictDimension Dimension
        => _dimension ??= QuestionDimensions.Settled(Subject, DimensionRole.Lead, Caveats) with { IsRequired = true };

    protected override IReadOnlyList<VerdictDimension> Dimensions => [Dimension];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var result = results[Dimension];

        return DirectionOf(result) switch
        {
            TrendDirection.Rising => MovedUp,
            TrendDirection.Falling => MovedDown,
            // The level held, so the only thing left to separate is how quiet it was while holding
            TrendDirection.Flat => IsJumpier(result) ? Jumpier : Settled,
            _ => null
        };
    }

    // Read from steadiness where it concluded clearly. Unclear is never read as no, so a swing nobody could judge
    // leaves the level reading as it stands rather than calling it jumpy.
    private static bool IsJumpier(DimensionResult result)
        => ClearDirection(result, SignalIdDictionary.Steadiness) == TrendDirection.Rising;
}
