using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>What the last five years of savings look like, rather than the last few months.</summary>
public class SavingsTrajectoryQuestion : TrajectoryQuestion
{
    public SavingsTrajectoryQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.SavingsTrajectory,
        "What is the long term trajectory of my savings?",
        "Whether savings have crept one way across the years, however small each month's move.");

    protected override SignalSubject Subject => SignalSubject.Savings;

    protected override VerdictReading CreptUp { get; } = new("building", "Building year on year",
        "Your savings have been building year on year.") { Sentiment = VerdictSentiment.Good };

    protected override VerdictReading CreptDown { get; } = new("draining", "Draining year on year",
        "Your savings have been draining away year on year.") { Sentiment = VerdictSentiment.Bad };

    // Neither good nor bad: it says what shape the years took, not whether the move was welcome
    protected override VerdictReading Stepped { get; } = new("stepped", "Changed rather than crept",
        "Your savings did not creep anywhere. They changed at a point and settled there.");

    protected override VerdictReading Holding { get; } = new("holding", "Holding across the years",
        "Your savings have held roughly where they were across the years.");
}
