using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Are my savings actually growing? Whether savings growth is sustained rather than one good month.
/// </summary>
/// <remarks>
/// Growth counts as steady only where most months rose as well as the total, so a year carried by one good month reads as
/// uneven rather than as steady growth.
/// </remarks>
public class SavingsGrowingQuestion : VerdictQuestion
{
    // Without savings there is nothing that could be growing
    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead,
        [
            SignalIdDictionary.PeriodComparison,
            SignalIdDictionary.SameMonthsLastYear,
            SignalIdDictionary.Direction,
            SignalIdDictionary.SmoothedDirection,
            SignalIdDictionary.MonthlyMovement
        ]) with { IsRequired = true };

    private static readonly VerdictReading GrowthStalling = new("growth-stalling", "Growth stalling",
        "Your savings have been growing, but not over the last few months.");

    private static readonly VerdictReading GrowingSteadily = new("growing-steadily", "Growing steadily",
        "Your savings are growing steadily, month after month.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading GrowingUnevenly = new("growing-unevenly", "Growing unevenly",
        "Your savings are growing, but not month after month: several months went the other way.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading Growing = new("growing", "Growing",
        "Your savings are growing.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading StartingToGrow = new("starting-to-grow", "Starting to grow",
        "Your savings have started growing over the last few months, after a spell without growth.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading NotGrowing = new("not-growing", "Not growing",
        "Your savings are holding steady rather than growing.");

    private static readonly VerdictReading Shrinking = new("shrinking", "Shrinking",
        "Your savings are falling rather than growing.") { Sentiment = VerdictSentiment.Bad };

    public SavingsGrowingQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.SavingsGrowing,
        "Are my savings actually growing?",
        "Whether savings growth is sustained rather than one good month.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var savings = results[Savings];

        // Whether most months rose, where that could be said clearly; null where it could not
        bool? mostMonthsRose = ClearConclusion(savings, SignalIdDictionary.MonthlyMovement) is { } monthly
            ? monthly == SignalConclusion.Rising
            : null;

        return (savings.Outcome, savings.RecentDirection) switch
        {
            (DimensionOutcome.Rising, TrendDirection.Flat or TrendDirection.Falling) => GrowthStalling,
            (DimensionOutcome.Rising, _) when mostMonthsRose == true => GrowingSteadily,
            (DimensionOutcome.Rising, _) when mostMonthsRose == false => GrowingUnevenly,
            (DimensionOutcome.Rising, _) => Growing,
            (DimensionOutcome.Flat or DimensionOutcome.Falling, TrendDirection.Rising) => StartingToGrow,
            (DimensionOutcome.Flat, _) => NotGrowing,
            (DimensionOutcome.Falling, _) => Shrinking,
            _ => null
        };
    }
}
