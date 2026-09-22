using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>Whether savings have held one level across the years, or moved to another.</summary>
public class SavingsSettledQuestion : SettledQuestion
{
    public SavingsSettledQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.SavingsSettled,
        "How settled have my savings been?",
        "Whether savings have held one level across the years, or moved to another and stayed there.");

    protected override SignalSubject Subject => SignalSubject.Savings;

    // A level that moved is judged as any movement is: more in savings is good news whatever shape the move took
    protected override VerdictReading MovedUp { get; } = new("moved-up", "Moved to a higher level",
        "Your savings moved up to a new level and have stayed there.") { Sentiment = VerdictSentiment.Good };

    protected override VerdictReading MovedDown { get; } = new("moved-down", "Moved to a lower level",
        "Your savings moved down to a new level and have stayed there.") { Sentiment = VerdictSentiment.Bad };

    protected override VerdictReading Jumpier { get; } = new("jumpier", "Holding, but jumpier",
        "Your savings have held their level, though the months are jumpier than they were.");

    // Holding is neither: the money did not go anywhere, so there is nothing to welcome or regret
    protected override VerdictReading Settled { get; } = new("settled", "Settled",
        "Your savings have held their level across the years.");
}
