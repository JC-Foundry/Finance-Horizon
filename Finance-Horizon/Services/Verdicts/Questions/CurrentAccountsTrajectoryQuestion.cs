using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>What the last five years of current accounts look like, rather than the last few months.</summary>
/// <remarks>
/// The type a long run reading serves best. A current account swings with the pay cycle, so a month to month reading
/// of it is mostly noise, and a creep too small for any single month to show is exactly what it hides.
/// </remarks>
public class CurrentAccountsTrajectoryQuestion : TrajectoryQuestion
{
    public CurrentAccountsTrajectoryQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CurrentAccountsTrajectory,
        "What is the long term trajectory of my current accounts?",
        "Whether current accounts have crept one way across the years, under the swing of the pay cycle.");

    protected override SignalSubject Subject => SignalSubject.Debit;

    protected override VerdictReading CreptUp { get; } = new("building", "Building year on year",
        "Your current accounts have been building year on year.") { Sentiment = VerdictSentiment.Good };

    protected override VerdictReading CreptDown { get; } = new("draining", "Draining year on year",
        "Your current accounts have been draining away year on year.") { Sentiment = VerdictSentiment.Bad };

    protected override VerdictReading Stepped { get; } = new("stepped", "Changed rather than crept",
        "Your current accounts did not creep anywhere. They changed at a point and settled there.");

    // Holding is good news for a float, which is what current accounts are: it is the level they are meant to keep
    protected override VerdictReading Holding { get; } = new("holding", "Holding across the years",
        "Your current accounts have held their level across the years.") { Sentiment = VerdictSentiment.Good };
}
