using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Which way current accounts are heading over the last few months.
/// </summary>
/// <remarks>
/// The catalogue answers this for savings, in whether they are actually growing, and for cards, in whether reliance on
/// credit is rising. It had no question about current accounts at all, so the direction the trend tile states for them
/// was the one reading on the page with nothing behind it to open.
/// <para>
/// A float rather than a store, so holding its level is good news and a fall matters more than a rise.
/// </para>
/// </remarks>
public class CurrentAccountsDirectionQuestion : VerdictQuestion
{
    private static readonly IReadOnlyList<string> Caveats =
        [SignalIdDictionary.Steadiness, SignalIdDictionary.UnusualMonths];

    private static readonly VerdictDimension CurrentAccounts =
        QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Caveats) with { IsRequired = true };

    private static readonly VerdictReading Building = new("building", "Building up",
        "Your current accounts have been building up.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading LessSettled = new("less-settled", "Holding, less settled",
        "Your current accounts are holding their level, but swinging more than they were.");

    private static readonly VerdictReading Holding = new("holding", "Holding steady",
        "Your current accounts are holding steady.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading Turning = new("turning", "Running down, but turning",
        "Your current accounts have been running down, though the last few months have turned.");

    private static readonly VerdictReading RunningDown = new("running-down", "Running down",
        "Your current accounts have been running down.") { Sentiment = VerdictSentiment.Bad };

    public CurrentAccountsDirectionQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.CurrentAccountsDirection,
        "What direction are my current accounts heading?",
        "Which way current accounts have moved over the last few months, under the swing of the pay cycle.");

    protected override IReadOnlyList<VerdictDimension> Dimensions => [CurrentAccounts];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var result = results[CurrentAccounts];

        return DirectionOf(result) switch
        {
            TrendDirection.Rising => Building,
            TrendDirection.Flat => IsSwingingMore(result) ? LessSettled : Holding,
            // A fall that has turned in the last few months is a different answer from one that has not
            TrendDirection.Falling => result.RecentDirection == TrendDirection.Rising ? Turning : RunningDown,
            _ => null
        };
    }

    private static bool IsSwingingMore(DimensionResult result)
        => ClearDirection(result, SignalIdDictionary.Steadiness) == TrendDirection.Rising;
}
