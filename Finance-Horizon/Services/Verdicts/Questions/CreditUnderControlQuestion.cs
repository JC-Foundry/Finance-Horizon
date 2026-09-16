using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my credit usage under control? Steady and manageable credit, against what is owed rising or swinging more.
/// </summary>
/// <remarks>
/// Under control means what is owed on cards is not rising and not swinging more than it did a year ago. Months that
/// stood out are said alongside the answer rather than deciding it, since one unusual month is not erratic use.
/// </remarks>
public class CreditUnderControlQuestion : VerdictQuestion
{
    // Without a card there is nothing to keep under control
    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead,
        [SignalIdDictionary.SmoothedDirection, SignalIdDictionary.ProjectedDirection],
        [SignalIdDictionary.Steadiness, SignalIdDictionary.UnusualMonths]) with { IsRequired = true };

    private static readonly VerdictReading RisingAndErratic = new("rising-and-erratic", "Rising and erratic",
        "What you owe on cards is rising, and swinging more than it did.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading Rising = new("rising", "Rising",
        "What you owe on cards is rising, so it is not fully under control.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading LessSettled = new("less-settled", "Less settled",
        "What you owe on cards is not rising, but it is swinging more than it did.");

    private static readonly VerdictReading ComingDown = new("coming-down", "Under control, coming down",
        // The sentence after this one gives the direction and the figures, so the opening answers the question instead
        // of saying the same thing first
        "Your credit use looks under control.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading UnderControl = new("under-control", "Under control",
        "Your credit use looks under control.") { Sentiment = VerdictSentiment.Good };

    public CreditUnderControlQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CreditUnderControl,
        "Is my credit usage under control?",
        "Steady and manageable credit, against what is owed rising or swinging more than it did.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var cards = results[Cards];
        var swingingMore = ClearConclusion(cards, SignalIdDictionary.Steadiness) == SignalConclusion.SwingingMore;

        return (cards.Outcome, swingingMore) switch
        {
            (DimensionOutcome.Rising, true) => RisingAndErratic,
            (DimensionOutcome.Rising, false) => Rising,
            (_, true) => LessSettled,
            (DimensionOutcome.Falling, _) => ComingDown,
            (DimensionOutcome.Flat, _) => UnderControl,
            _ => null
        };
    }
}
