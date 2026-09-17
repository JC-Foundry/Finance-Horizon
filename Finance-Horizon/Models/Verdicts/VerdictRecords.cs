using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;

namespace Finance_Horizon.Models.Verdicts;

/// <summary>One entry in the question catalogue: the question, and what it is really judging.</summary>
/// <param name="Id">A fixed slug from <see cref="QuestionIdDictionary"/>.</param>
/// <param name="Question">The question as the user reads it.</param>
/// <param name="Judging">What the question is really judging, in a sentence.</param>
public sealed record QuestionDefinition(string Id, string Question, string Judging);

/// <summary>
/// One thing a question needs to know: a subject, the signals that vote on which way it is heading, and what counts as
/// good news for the question.
/// </summary>
/// <param name="Name">How the dimension is headed in the detailed report.</param>
/// <param name="GoodNews">The directions that are good news for this question, which the detailed report is coloured by.</param>
/// <param name="Votes">
/// The ids of the signals whose findings vote. Each must carry a weight, and reach the kind of conclusion the dimension is
/// judged on: direction or comparison conclusions, or steadiness ones.
/// </param>
/// <param name="Caveats">The ids of the signals read alongside without voting, such as steadiness and unusual months.</param>
public sealed record VerdictDimension(
    string Name,
    SignalSubject Subject,
    DimensionRole Role,
    IReadOnlyList<TrendDirection> GoodNews,
    IReadOnlyList<string> Votes,
    IReadOnlyList<string> Caveats)
{
    /// <summary>
    /// Whether the question only applies where the user has this subject at all, as a question about accumulating wealth
    /// needs savings.
    /// </summary>
    public bool IsRequired { get; init; }

    /// <summary>What the dimension is judged on: which way its subject is heading, or how much it swings.</summary>
    public DimensionMeasure Measure { get; init; } = DimensionMeasure.Direction;

    /// <summary>How the short answer describes what this subject did, for this question.</summary>
    public DimensionFraming Framing { get; init; } = DimensionFraming.Direction;

    /// <summary>
    /// The horizon the framing speaks from, where it needs one, such as the six months a question compares against the
    /// six before. Null to take the longest the signal reached.
    /// </summary>
    public int? FramingMonths { get; init; }
}

/// <summary>A reading a question can come to, and the sentence its short answer opens with.</summary>
public sealed record VerdictReading(string Id, string Name, string Opening)
{
    /// <summary>
    /// Whether this reading is good news, bad news or neither, for the question it answers.
    /// </summary>
    /// <remarks>
    /// Neutral unless a reading says otherwise, which is the safe way round: a reading nobody has judged shows in the
    /// app's own colour rather than being coloured green or red by accident.
    /// </remarks>
    public VerdictSentiment Sentiment { get; init; } = VerdictSentiment.Neutral;
}

/// <summary>What one dimension came to: which way it is heading, and what that rests on.</summary>
/// <param name="Outcome">The direction the longer run of findings carries, or why there is none.</param>
/// <param name="RecentDirection">Where the recent months carry a different direction, that direction; otherwise null.</param>
/// <param name="Confidence">How sure the result is, or null where it reached no direction.</param>
/// <param name="Used">The findings that voted.</param>
/// <param name="SetAside">The findings that could not vote, and why.</param>
/// <param name="Caveats">The caveat findings that reached a conclusion confidently enough to mention.</param>
public sealed record DimensionResult(
    VerdictDimension Dimension,
    DimensionOutcome Outcome,
    TrendDirection? RecentDirection,
    ConfidenceLevel? Confidence,
    IReadOnlyList<SignalFinding> Used,
    IReadOnlyList<SetAsideFinding> SetAside,
    IReadOnlyList<SignalFinding> Caveats)
{
    /// <summary>
    /// The findings that actually carried the vote: one per signal in each stretch of months read.
    /// </summary>
    /// <remarks>
    /// <see cref="Used"/> holds every finding eligible to vote, which the reading helpers still read across. Only these
    /// were weighed, so only these are shown as what counted.
    /// </remarks>
    public IReadOnlyList<SignalFinding> Voted { get; init; } = [];

    /// <summary>The direction the years behind the settled run carry, or null where they carry none or were not read.</summary>
    public TrendDirection? LongRunDirection { get; init; }

    /// <summary>How many months the long run reached back over, or null where none was read.</summary>
    public int? LongRunMonths { get; init; }

    /// <summary>
    /// Whether the direction was only reached by leaning on the recent months, the year behind them pulling several ways.
    /// </summary>
    /// <remarks>
    /// Never confident, and always said, so a result the evidence did not settle on its own cannot read as though it had.
    /// </remarks>
    public bool LeansOnRecent { get; init; }

    /// <summary>Whether the dimension reached a direction, a recent change included.</summary>
    public bool HasDirection => Outcome is DimensionOutcome.Rising or DimensionOutcome.Flat or DimensionOutcome.Falling;
}

/// <summary>The figure a dimension's direction is described by, wherever it is described.</summary>
/// <param name="PerMonth">
/// The average monthly movement pointing the dimension's way, signed. Null where the dimension holds steady, or no finding
/// pointing its way carries a monthly figure.
/// </param>
/// <param name="Months">The stretch of months the direction is read over.</param>
public sealed record DirectionHeadline(decimal? PerMonth, int Months);

/// <summary>A dimension's last few months set against the year behind them.</summary>
/// <param name="Change">How the two stretches compare.</param>
/// <param name="Sentiment">Whether that is good news: momentum improving is good, and weakening is bad.</param>
/// <param name="Recent">Which way the recent months went, or null where that could not be read.</param>
/// <param name="Longer">Which way the year went, or null where that could not be read.</param>
/// <param name="RecentPerMonth">
/// The recent months' average monthly movement, signed. Null where they held steady, or no figure points their way.
/// </param>
/// <param name="LongerPerMonth">The year's average monthly movement, on the same terms.</param>
public sealed record DimensionMomentum(
    MomentumChange Change,
    VerdictSentiment Sentiment,
    TrendDirection? Recent,
    TrendDirection? Longer,
    decimal? RecentPerMonth,
    decimal? LongerPerMonth);

/// <summary>Every dimension's result, looked up by the dimension a question declared.</summary>
public sealed record DimensionResults(IReadOnlyList<DimensionResult> All)
{
    public DimensionResult this[VerdictDimension dimension]
        => All.FirstOrDefault(r => r.Dimension == dimension)
           ?? throw new ArgumentException($"The question did not judge {dimension.Name}.", nameof(dimension));
}

/// <summary>A finding that could not vote, and why.</summary>
public sealed record SetAsideFinding(SignalFinding Finding, SetAsideReason Reason);

/// <summary>A question answered: the short answer, and the detailed report behind it, already written.</summary>
/// <param name="Reading">The named reading, where the question came to one.</param>
/// <param name="Summary">The short answer, sentence by sentence.</param>
/// <param name="Sections">The detailed report: a section for each dimension the user has.</param>
/// <param name="AsAt">The month the answer is as at.</param>
public sealed record VerdictAnswer(
    QuestionDefinition Question,
    VerdictOutcome Outcome,
    VerdictReading? Reading,
    IReadOnlyList<string> Summary,
    IReadOnlyList<VerdictSection> Sections,
    DateTime AsAt,
    bool IsDashboard = false)
{
    /// <summary>
    /// Whether the answer is good news, bad news or neither: its reading's, or neutral where it reached none.
    /// </summary>
    /// <remarks>
    /// An answer with no reading is never coloured. Partly answered, no clear answer and not enough to say all say the
    /// application could not settle the question, which is not itself good or bad news.
    /// </remarks>
    public VerdictSentiment Sentiment => Reading?.Sentiment ?? VerdictSentiment.Neutral;
}

/// <summary>One dimension in a detailed report, already written.</summary>
/// <param name="Result">What the dimension came to, such as "Rising, confident".</param>
/// <param name="Tone">
/// A design system tone for the result: success where it is good news for the question, danger where it is not, and
/// secondary where there is no direction.
/// </param>
/// <param name="Used">The findings that counted.</param>
/// <param name="Caveats">The findings worth knowing about that did not vote.</param>
/// <param name="SetAside">The findings that could not count, each with why.</param>
/// <param name="LeftOut">What was left out of every finding, such as a closed account.</param>
/// <param name="Context">
/// What the findings were measured against, such as how much the subject usually swings, each said once for the subject
/// rather than repeated beneath every finding that used it.
/// </param>
public sealed record VerdictSection(
    string Heading,
    string Result,
    string Tone,
    IReadOnlyList<VerdictEvidence> Used,
    IReadOnlyList<VerdictEvidence> Caveats,
    IReadOnlyList<VerdictEvidence> SetAside,
    IReadOnlyList<string> LeftOut,
    IReadOnlyList<string> Context);

/// <summary>One finding as the detailed report shows it.</summary>
/// <param name="Conclusion">What it concluded, such as "Falling" or "About the same".</param>
/// <param name="Horizon">How far back it looked, such as "Over 12 months".</param>
/// <param name="Lines">What it measured, or why it could not count, line by line.</param>
/// <param name="ReportPage">The report page that shows what it measures, or null where none does.</param>
public sealed record VerdictEvidence(
    string Title,
    string Conclusion,
    string Horizon,
    IReadOnlyList<string> Lines,
    string? ReportPage);
