using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Helpers.Verdicts;

/// <summary>
/// How a dimension's findings come to one result: a vote, weighted by each finding's signal and how confident it is.
/// </summary>
/// <remarks>
/// Pure, like the report analysis helpers: findings in and a result out. Every threshold is a starting point, to tune
/// against real data. See docs/design/question-catalogue.md.
/// <para>
/// Whether there is enough to say and which way things point are kept apart. Enough rests on the data behind the findings,
/// and the vote on how clearly each sits on one side of its line. Plenty recorded but close to call therefore reads as no
/// clear direction, never as not enough to say.
/// </para>
/// </remarks>
public static class VerdictAnalysis
{
    /// <summary>
    /// The least a finding's data has to be trusted for it to vote or be read alongside, and the least confidence a
    /// reading needs to rely on one signal's conclusion.
    /// </summary>
    public const decimal MinimumConfidence = 0.4m;

    /// <summary>The share of the weight that voted which a direction needs to carry it.</summary>
    public const decimal CarryingShare = 0.6m;

    /// <summary>
    /// The share of the weight every finding could have carried that the data behind the voting findings has to carry for
    /// there to be enough to say.
    /// </summary>
    public const decimal EnoughEvidenceShare = 0.4m;

    /// <summary>The share of the voting weight a direction needs for its result to be confident.</summary>
    public const decimal ConfidentShare = 0.75m;

    /// <summary>The share of the possible weight that has to vote for a result to be confident.</summary>
    public const decimal ConfidentVotedShare = 0.6m;

    /// <summary>The longest horizon read as the recent months rather than as part of the longer run.</summary>
    public const int RecentHorizonMonths = 3;

    /// <summary>
    /// The longest horizon read as the settled run, which is what a dimension's direction is taken from. Anything longer
    /// is the long run behind it.
    /// </summary>
    /// <remarks>
    /// The long run is read apart rather than pooled with the settled run, so that reaching back several years adds what
    /// the years before say without a three year comparison deciding an answer about where things are heading now.
    /// </remarks>
    public const int SettledHorizonMonths = 12;

    /// <summary>
    /// What a dimension comes to from its findings.
    /// </summary>
    /// <param name="votes">Every finding about the dimension's subject from the signals that vote on it.</param>
    /// <param name="caveats">Every finding about the subject from the signals read alongside it.</param>
    /// <remarks>
    /// The longer run decides the direction. The recent months are weighed on their own, so a turn in the last few months
    /// is reported as one rather than being averaged away by the year before it.
    /// </remarks>
    public static DimensionResult Judge(VerdictDimension dimension, IReadOnlyList<SignalFinding> votes,
        IReadOnlyList<SignalFinding> caveats)
    {
        // Signals leave out a type with no open accounts, so no findings at all means the user has none of the subject
        if (votes.Count == 0)
            return new DimensionResult(dimension, DimensionOutcome.Absent, null, null, [], [], []);

        var used = new List<SignalFinding>();
        var setAside = new List<SetAsideFinding>();

        foreach (var finding in votes)
        {
            // A mistake in a question's declaration rather than anything the data could cause
            if (!CanVote(finding.Signal, dimension.Measure))
                throw new InvalidOperationException($"{finding.Signal.Title} cannot vote on {dimension.Name}.");

            if (!finding.IsConclusive)
                setAside.Add(new SetAsideFinding(finding, SetAsideReason.NotEnoughToSay));
            // Only too little data sets a finding aside. One close to its line still votes, for as little as its clarity
            // allows.
            else if (finding.Confidence.DataScore < MinimumConfidence)
                setAside.Add(new SetAsideFinding(finding, SetAsideReason.TooLittleData));
            else
                used.Add(finding);
        }

        // Read alongside on the same terms a finding votes on: a conclusion, and enough data behind it
        var readAlongside = caveats
            .Where(f => f.IsConclusive && f.Confidence.DataScore >= MinimumConfidence)
            .ToList()
            .AsReadOnly();

        var usedSet = new HashSet<SignalFinding>(used, ReferenceEqualityComparer.Instance);
        var settled = Tally.Of(
            votes.Where(f => f.HorizonMonths > RecentHorizonMonths && f.HorizonMonths <= SettledHorizonMonths), usedSet);
        var recent = Tally.Of(votes.Where(f => f.HorizonMonths <= RecentHorizonMonths), usedSet);
        var longRun = Tally.Of(votes.Where(f => f.HorizonMonths > SettledHorizonMonths), usedSet);

        var voted = settled.Voting.Concat(recent.Voting).Concat(longRun.Voting).ToList().AsReadOnly();

        DimensionResult ResultOf(DimensionOutcome outcome, TrendDirection? recentDirection, ConfidenceLevel? confidence)
            => new(dimension, outcome, recentDirection, confidence, used.AsReadOnly(), setAside.AsReadOnly(),
                readAlongside)
            {
                Voted = voted,
                LongRunDirection = longRun.Carried,
                LongRunMonths = longRun.Voting.Count == 0 ? null : longRun.Voting.Max(f => f.HorizonMonths)
            };

        if (!settled.IsEnough)
            return ResultOf(DimensionOutcome.NotEnoughToSay, null, null);

        // A settled run pulling several ways still says nothing about where the last few months went. Carrying the recent
        // direction through means a subject that is higher than a year ago, flat over the year and falling now says the
        // falling part rather than only that it cannot be summed up.
        if (settled.Carried is not { } direction)
            return ResultOf(DimensionOutcome.Mixed, recent.Carried, null);

        TrendDirection? recentDirection = recent.Carried is { } turn && turn != direction ? turn : null;

        var confidence = settled.Agreement >= ConfidentShare && settled.VotedShare >= ConfidentVotedShare
            ? ConfidenceLevel.Confident
            : ConfidenceLevel.FairlyConfident;

        return ResultOf(OutcomeOf(direction), recentDirection, confidence);
    }

    /// <summary>
    /// Which way a conclusion points: higher is rising and lower is falling, and for steadiness, swinging more is rising
    /// and steadier is falling.
    /// </summary>
    public static TrendDirection DirectionOf(SignalConclusion conclusion) => conclusion switch
    {
        SignalConclusion.Rising or SignalConclusion.Higher or SignalConclusion.SwingingMore => TrendDirection.Rising,
        SignalConclusion.Flat or SignalConclusion.AboutTheSame or SignalConclusion.AsSteady => TrendDirection.Flat,
        SignalConclusion.Falling or SignalConclusion.Lower or SignalConclusion.Steadier => TrendDirection.Falling,
        _ => throw new ArgumentOutOfRangeException(nameof(conclusion), conclusion, "Not a conclusion that points a way.")
    };

    /// <summary>The direction a dimension came to, or null where it came to none.</summary>
    public static TrendDirection? DirectionOf(DimensionOutcome outcome) => outcome switch
    {
        DimensionOutcome.Rising => TrendDirection.Rising,
        DimensionOutcome.Flat => TrendDirection.Flat,
        DimensionOutcome.Falling => TrendDirection.Falling,
        _ => null
    };

    private static DimensionOutcome OutcomeOf(TrendDirection direction) => direction switch
    {
        TrendDirection.Rising => DimensionOutcome.Rising,
        TrendDirection.Falling => DimensionOutcome.Falling,
        _ => DimensionOutcome.Flat
    };

    // Direction and comparison signals vote on which way a subject is heading, and steadiness on how much it swings. A
    // signal with no weight never votes.
    private static bool CanVote(SignalDefinition signal, DimensionMeasure measure)
        => signal.Weight != SignalWeight.None && measure switch
        {
            DimensionMeasure.Steadiness => signal.Kind == SignalKind.Steadiness,
            _ => signal.Kind is SignalKind.Direction or SignalKind.Comparison
        };

    // For a group of findings: the weight every one could have carried, what the data behind those voting carries, the
    // weight each direction was voted, and the direction carrying the most of it
    private sealed record Tally(
        decimal Possible,
        decimal Evidence,
        decimal Voted,
        TrendDirection? Leading,
        decimal LeadingWeight,
        IReadOnlyList<SignalFinding> Voting)
    {
        public static Tally Of(IEnumerable<SignalFinding> group, IReadOnlySet<SignalFinding> used)
        {
            var findings = group.ToList();
            var voting = findings.Where(used.Contains).ToList().AsReadOnly();

            // At full confidence, each signal in the group, voting or not, would carry its whole weight once, however
            // many horizons it measured over
            var possible = findings.GroupBy(f => f.Signal.Id).Sum(g => (decimal)(int)g.First().Signal.Weight);

            // A signal's weight is shared between the horizons it voted at, so several overlapping views of one movement
            // carry one signal's weight between them rather than one each. Every horizon still votes, so where a signal's
            // own horizons disagree that disagreement is kept rather than resolved by picking one of them.
            var share = voting
                .GroupBy(f => f.Signal.Id)
                .ToDictionary(g => g.Key, g => 1m / g.Count());

            decimal WeightOf(SignalFinding finding) => finding.WeightedConfidence * share[finding.Signal.Id];

            // What the data behind the voting findings carries, however close to a line each sits
            var evidence = voting.Sum(f => (int)f.Signal.Weight * share[f.Signal.Id] * f.Confidence.DataScore);

            var byDirection = voting
                .GroupBy(f => DirectionOf(f.Conclusion))
                .Select(g => (Direction: g.Key, Weight: g.Sum(WeightOf)))
                .OrderByDescending(g => g.Weight)
                .ToList();

            return byDirection.Count == 0
                ? new Tally(possible, evidence, 0, null, 0, voting)
                : new Tally(possible, evidence, byDirection.Sum(g => g.Weight), byDirection[0].Direction,
                    byDirection[0].Weight, voting);
        }

        public bool IsEnough => Evidence > 0 && Evidence >= Possible * EnoughEvidenceShare;

        // A tie can never carry, since two directions cannot each hold the share needed. Nor can findings sitting so
        // exactly on their lines that nothing was voted at all.
        public TrendDirection? Carried => IsEnough && Voted > 0 && LeadingWeight >= Voted * CarryingShare ? Leading : null;

        public decimal Agreement => Voted == 0 ? 0 : LeadingWeight / Voted;

        public decimal VotedShare => Possible == 0 ? 0 : Voted / Possible;
    }
}
