using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Am I better off than this time last year? A like-for-like comparison with the same months a year earlier.
/// </summary>
/// <remarks>
/// Reads every account type against the same months a year earlier, which takes the season out. This time of year means
/// the most recent stretch that could be compared clearly: the last 3 months, or failing that 6, or 12.
/// </remarks>
public class BetterThanLastYearQuestion : VerdictQuestion
{
    private static readonly IReadOnlyList<string> Votes =
    [
        SignalIdDictionary.SameMonthsLastYear,
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.Direction
    ];

    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.AgainstLastYear };
    private static readonly VerdictDimension CurrentAccounts = QuestionDimensions.CurrentAccounts(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.AgainstLastYear };
    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead, Votes)
        with { Framing = DimensionFraming.AgainstLastYear };

    private static readonly VerdictReading BetterOff = new("better-off", "Better off",
        "You are better off than this time last year.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading WorseOff = new("worse-off", "Worse off",
        "You are worse off than this time last year.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading BetterAndWorse = new("better-and-worse", "Better and worse",
        "You are better off than this time last year in some ways, and worse off in others.");

    private static readonly VerdictReading AboutTheSame = new("about-the-same", "About the same",
        "You are about as well off as this time last year.");

    public BetterThanLastYearQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.BetterThanLastYear,
        "Am I better off than this time last year?",
        "A like-for-like comparison with the same months a year earlier, the season taken out.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var present = Present(results);
        int better = 0, worse = 0, same = 0;

        foreach (var result in present)
        {
            // The most recent stretch that could be compared like for like, shortest first
            var againstLastYear = ClearDirection(result, SignalIdDictionary.SameMonthsLastYear,
                SignalHorizons.All.ToArray());

            if (IsImprovement(result, againstLastYear))
                better++;
            else if (IsWorsening(result, againstLastYear))
                worse++;
            else if (againstLastYear == TrendDirection.Flat)
                same++;
        }

        if (better > 0 && worse > 0)
            return BetterAndWorse;

        if (better > 0)
            return BetterOff;

        if (worse > 0)
            return WorseOff;

        return same == present.Count ? AboutTheSame : null;
    }
}
