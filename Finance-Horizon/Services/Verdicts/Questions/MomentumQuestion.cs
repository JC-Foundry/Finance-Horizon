using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Is my financial momentum improving or weakening? Whether the rate and direction of change is itself getting better or
/// worse.
/// </summary>
/// <remarks>
/// Reads every account type, setting the last 3 months against the last 12 by <see cref="VerdictAnalysis.MomentumOf"/>,
/// which each type's sentence is written from too.
/// </remarks>
public class MomentumQuestion : VerdictQuestion
{
    private static readonly VerdictDimension Savings = QuestionDimensions.Savings(DimensionRole.Lead)
        with { Framing = DimensionFraming.Pace };
    private static readonly VerdictDimension CurrentAccounts = QuestionDimensions.CurrentAccounts(DimensionRole.Lead)
        with { Framing = DimensionFraming.Pace };
    private static readonly VerdictDimension Cards = QuestionDimensions.Cards(DimensionRole.Lead)
        with { Framing = DimensionFraming.Pace };

    private static readonly VerdictReading Improving = new("momentum-improving", "Gaining momentum",
        "Your financial momentum is improving.") { Sentiment = VerdictSentiment.Good };

    private static readonly VerdictReading Weakening = new("momentum-weakening", "Losing momentum",
        "Your financial momentum is weakening.") { Sentiment = VerdictSentiment.Bad };

    private static readonly VerdictReading ImprovingAndWeakening = new("momentum-mixed", "Gaining and losing momentum",
        "Your momentum is improving in some ways and weakening in others.");

    private static readonly VerdictReading Steady = new("momentum-steady", "Steady momentum",
        "Your financial momentum is holding steady.");

    public MomentumQuestion(SignalFindings findings)
        : base(findings)
    {
    }

    public override QuestionDefinition Definition { get; } = new(
        QuestionIdDictionary.Momentum,
        "Is my financial momentum improving or weakening?",
        "Whether the rate and direction of change is itself getting better or worse.");

    protected override IReadOnlyList<VerdictDimension> Dimensions { get; } = [Savings, CurrentAccounts, Cards];

    protected override VerdictReading? Read(DimensionResults results)
    {
        var momentum = Present(results).Select(r => VerdictAnalysis.MomentumOf(r).Sentiment).ToList();

        return (momentum.Contains(VerdictSentiment.Good), momentum.Contains(VerdictSentiment.Bad)) switch
        {
            (true, true) => ImprovingAndWeakening,
            (true, false) => Improving,
            (false, true) => Weakening,
            _ => Steady
        };
    }
}
