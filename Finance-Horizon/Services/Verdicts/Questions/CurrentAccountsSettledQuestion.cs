using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>Whether current accounts have held one level across the years, or moved to another.</summary>
public class CurrentAccountsSettledQuestion : SettledQuestion
{
    public CurrentAccountsSettledQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CurrentAccountsSettled,
        "How settled have my current accounts been?",
        "Whether current accounts have held one level across the years, or moved to another and stayed there.");

    protected override SignalSubject Subject => SignalSubject.Debit;

    protected override VerdictReading MovedUp { get; } = new("moved-up", "Moved to a higher level",
        "Your current accounts moved up to a new level and have stayed there.")
    {
        Sentiment = VerdictSentiment.Good
    };

    protected override VerdictReading MovedDown { get; } = new("moved-down", "Moved to a lower level",
        "Your current accounts moved down to a new level and have stayed there.")
    {
        Sentiment = VerdictSentiment.Bad
    };

    protected override VerdictReading Jumpier { get; } = new("jumpier", "Holding, but jumpier",
        "Your current accounts have held their level, though the months are jumpier than they were.");

    protected override VerdictReading Settled { get; } = new("settled", "Settled",
        "Your current accounts have held their level across the years.");
}
