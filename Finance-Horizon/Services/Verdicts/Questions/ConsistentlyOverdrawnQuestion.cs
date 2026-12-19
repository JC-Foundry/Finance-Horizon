using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Whether current accounts sit below zero as a habit rather than as a dip before payday.
/// </summary>
/// <remarks>
/// The first question that reads where a figure stands rather than which way it is heading. Everything else is
/// direction, comparison or swing, so a current account steadily overdrawn read as perfectly healthy.
/// <para>
/// <b>Persistence, not depth.</b> How far below zero is not comparable, since the snapshot convention decides whether
/// a figure is taken before or after payday and someone recording before payday may sit a little under every month
/// quite comfortably. How often is a different claim: every month below zero means the account never recovers even at
/// the fullest point of its own cycle.
/// </para>
/// <para>
/// Current accounts only, since savings and what is owed on a card cannot be below zero.
/// </para>
/// </remarks>
public class ConsistentlyOverdrawnQuestion : VerdictQuestion
{
    /// <summary>
    /// Which way they are heading is read alongside, which is what separates overdrawn and climbing out from overdrawn
    /// and sinking. The months that stood out are context for both.
    /// </summary>
    private static readonly IReadOnlyList<string> Caveats =
        [SignalIdDictionary.Direction, SignalIdDictionary.UnusualMonths];

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.BelowZero(DimensionRole.Lead, Caveats) with { IsRequired = true };

    // Neither good nor bad: being overdrawn is bad and climbing out of it is good, and one badge cannot say both
    private static readonly VerdictReading Climbing = new("climbing", "Overdrawn, but climbing out",
        "Your current accounts have been below zero every month, though they are climbing.");

    private static readonly VerdictReading Consistently = new("consistently", "Consistently overdrawn",
        "Your current accounts have been below zero every month recorded.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading SometimesImproving = new("sometimes-improving",
        "Overdrawn at times, improving", "Your current accounts dip below zero, though they are climbing.");

    // Dipping below zero before payday is a recording convention rather than a difficulty
    private static readonly VerdictReading Sometimes = new("sometimes", "Overdrawn at times",
        "Your current accounts dip below zero some months.");

    private static readonly VerdictReading Never = new("never", "Never overdrawn",
        "Your current accounts have stayed above zero throughout.") { Sentiment = VerdictSentiment.Good };

    public ConsistentlyOverdrawnQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.ConsistentlyOverdrawn,
        "Am I consistently overdrawn?",
        "Whether current accounts sit below zero as a habit rather than as a dip before payday.");

    protected override IReadOnlyList<VerdictDimension> Dimensions => [CurrentAccounts];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var result = results[CurrentAccounts];

        // Rising means below zero throughout, and falling never below it, as the level measure reads them
        return (DirectionOf(result), IsClimbing(result)) switch
        {
            (TrendDirection.Rising, true) => Climbing,
            (TrendDirection.Rising, false) => Consistently,
            (TrendDirection.Flat, true) => SometimesImproving,
            (TrendDirection.Flat, false) => Sometimes,
            (TrendDirection.Falling, _) => Never,
            _ => null
        };
    }

    // Only where direction concluded clearly, since unclear is never read as no: a direction nobody could judge leaves
    // the answer as what the count alone says rather than claiming things are not improving.
    private static bool IsClimbing(DimensionResult result)
        => ClearDirection(result, SignalIdDictionary.Direction) == TrendDirection.Rising;
}
