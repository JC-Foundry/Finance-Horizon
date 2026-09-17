using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Am I becoming more reliant on credit? Whether what is owed on cards is structurally rising.
/// </summary>
/// <remarks>
/// A rise counts as reliance where it runs through the longer stretch and most months rose. A rise over the last few
/// months that is no higher than the same months a year earlier is the time of year rather than reliance, such as a
/// December on the card.
/// </remarks>
public class CreditRelianceQuestion : VerdictQuestion
{
    // Without a card there is nothing to be relying on
    private static readonly VerdictDimension Cards =
        QuestionDimensions.Cards(DimensionRole.Lead) with { IsRequired = true };

    private static readonly VerdictReading MoreReliant = new("more-reliant", "More reliant",
        "You are becoming more reliant on credit: what you owe on cards has been rising month after month.")
        { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading OwingMoreUnevenly = new("owing-more-unevenly", "Owing more, unevenly",
        "What you owe on cards has risen, though not month after month.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading OwingMore = new("owing-more", "Owing more",
        "What you owe on cards has risen.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading UpForTheTimeOfYear = new("up-for-the-time-of-year", "Up for the time of year",
        "What you owe on cards has risen lately, but no more than at this time last year.");

    private static readonly VerdictReading RecentlyRising = new("recently-rising", "Recently rising",
        "What you owe on cards has started rising over the last few months.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading LessReliant = new("less-reliant", "Less reliant",
        "You are becoming less reliant on credit: what you owe on cards is coming down.")
        { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading NotMoreReliant = new("not-more-reliant", "Not more reliant",
        "You are not becoming more reliant on credit: what you owe on cards is holding steady.")
        { Sentiment = VerdictSentiment.Good };

    public CreditRelianceQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CreditReliance,
        "Am I becoming more reliant on credit?",
        "Whether what is owed on cards is structurally rising.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var cards = results[Cards];

        // Whether most months rose, where that could be said clearly; null where it could not
        bool? mostMonthsRose = ClearConclusion(cards, SignalIdDictionary.MonthlyMovement) is { } monthly
            ? monthly == SignalConclusion.Rising
            : null;

        // The recent months against the same months a year earlier, which is what tells the season from a real rise
        var noHigherThanLastYear = ClearConclusion(cards, SignalIdDictionary.SameMonthsLastYear,
            VerdictAnalysis.RecentHorizonMonths) is SignalConclusion.AboutTheSame or SignalConclusion.Lower;

        // Reliance is a rise through the longer stretch. A rise the result only reached by leaning on the recent months is
        // a recent rise, which may yet be the time of year.
        var structural = !cards.LeansOnRecent;
        var risingRecently = cards.RecentDirection == TrendDirection.Rising
                             || (cards.LeansOnRecent && cards.Outcome == DimensionOutcome.Rising);

        return (cards.Outcome, risingRecently) switch
        {
            (DimensionOutcome.Rising, _) when structural && mostMonthsRose == true => MoreReliant,
            (DimensionOutcome.Rising, _) when structural && mostMonthsRose == false => OwingMoreUnevenly,
            (DimensionOutcome.Rising, _) when structural => OwingMore,
            (_, true) when noHigherThanLastYear => UpForTheTimeOfYear,
            (_, true) => RecentlyRising,
            (DimensionOutcome.Falling, _) => LessReliant,
            (DimensionOutcome.Flat, _) => NotMoreReliant,
            _ => null
        };
    }
}
