using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>What the last five years of what is owed on cards look like, rather than the last few months.</summary>
/// <remarks>
/// The case the long run reading was built for. What is owed can climb by less each month than the figure usually
/// swings, year after year, and every reading of direction will call it steady the whole time.
/// </remarks>
public class CardsTrajectoryQuestion : TrajectoryQuestion
{
    public CardsTrajectoryQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CardsTrajectory,
        "What is the long term trajectory of what I owe?",
        "Whether what is owed on cards has crept one way across the years, however small each month's move.");

    protected override SignalSubject Subject => SignalSubject.Credit;

    protected override VerdictReading CreptUp { get; } = new("owing-more", "Owing more year on year",
        "What you owe on cards has been creeping up year after year.") { Sentiment = VerdictSentiment.Bad };

    protected override VerdictReading CreptDown { get; } = new("clearing", "Clearing year on year",
        "What you owe on cards has been coming down year after year.") { Sentiment = VerdictSentiment.Good };

    protected override VerdictReading Stepped { get; } = new("stepped", "Changed rather than crept",
        "What you owe on cards did not creep anywhere. It changed at a point and settled there.");

    protected override VerdictReading Holding { get; } = new("holding", "Holding across the years",
        "What you owe on cards has held roughly where it was across the years.")
    {
        Sentiment = VerdictSentiment.Good
    };
}
