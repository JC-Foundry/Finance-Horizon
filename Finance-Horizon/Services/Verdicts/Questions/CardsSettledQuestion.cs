using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>Whether what is owed on cards has held one level across the years, or moved to another.</summary>
/// <remarks>
/// A change in how a card is used shows here rather than anywhere else. Moving from occasional spending to putting
/// most things on a card is a step to a new level, which every reading of direction sees as a rise while it is inside
/// the window and as nothing at all once it has passed out of it.
/// </remarks>
public class CardsSettledQuestion : SettledQuestion
{
    public CardsSettledQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CardsSettled,
        "How settled has what I owe been?",
        "Whether what is owed on cards has held one level across the years, or moved to another and stayed there.");

    protected override SignalSubject Subject => SignalSubject.Credit;

    // Reversed against the other two, as a card's figure always is: more owed is the unwelcome direction
    protected override VerdictReading MovedUp { get; } = new("moved-up", "Moved to a higher level",
        "What you owe on cards moved up to a new level and has stayed there.")
    {
        Sentiment = VerdictSentiment.Bad
    };

    protected override VerdictReading MovedDown { get; } = new("moved-down", "Moved to a lower level",
        "What you owe on cards moved down to a new level and has stayed there.")
    {
        Sentiment = VerdictSentiment.Good
    };

    protected override VerdictReading Jumpier { get; } = new("jumpier", "Holding, but jumpier",
        "What you owe on cards has held its level, though the months are jumpier than they were.");

    protected override VerdictReading Settled { get; } = new("settled", "Settled",
        "What you owe on cards has held its level across the years.");
}
