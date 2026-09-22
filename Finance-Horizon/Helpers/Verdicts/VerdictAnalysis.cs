using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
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
/// <para>
/// Where the settled run pulls several ways, the result leans on the recent months before calling it mixed. That is a
/// judgement the evidence did not make on its own, so it is never confident and it is always said. A question about the
/// longer run itself reads its own findings for that, rather than the result being judged differently for it.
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
    /// How much a year-on-year comparison counts for where a mixed result leans on the recent months.
    /// </summary>
    /// <remarks>
    /// Half rather than nothing. It reaches back a year however short its horizon, which should not be enough on its own to
    /// hold a clear recent turn at mixed, but it is also what takes the season out, and a strong one can still do so.
    /// </remarks>
    public const decimal LeaningYearOnYearShare = 0.5m;

    /// <summary>
    /// How many times faster the recent pace has to be than the year's for momentum to pick up, or slower for it to ease
    /// off.
    /// </summary>
    public const decimal PaceRatio = 1.5m;

    /// <summary>
    /// What a dimension comes to from its findings.
    /// </summary>
    /// <param name="votes">Every finding about the dimension's subject from the signals that vote on it.</param>
    /// <param name="caveats">Every finding about the subject from the signals read alongside it.</param>
    /// <remarks>
    /// The longer run decides the direction. The recent months are weighed on their own, so a turn in the last few months
    /// is reported as one rather than being averaged away by the year before it.
    /// <para>
    /// What a dimension comes to depends only on its votes, never on what is read alongside it. Every question votes the
    /// same signals for a subject, so a subject comes to the same result on every card and in the trend tiles.
    /// </para>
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

        // A dimension about the long run is decided by its long run findings. Holding a signal that reads five years
        // back from deciding would leave the settled run empty, so such a dimension could only ever answer that there
        // was not enough to say, however much was recorded. The rule stands everywhere else: a comparison reaching back
        // three years still never settles a question about where things are heading now.
        var readsLongRun = dimension.Measure is DimensionMeasure.Drift or DimensionMeasure.Settledness;

        var settled = Tally.Of(
            votes.Where(f => f.HorizonMonths > RecentHorizonMonths
                             && (readsLongRun || f.HorizonMonths <= SettledHorizonMonths)), usedSet);
        var recent = Tally.Of(votes.Where(f => f.HorizonMonths <= RecentHorizonMonths), usedSet);
        var longRun = Tally.Of(
            votes.Where(f => !readsLongRun && f.HorizonMonths > SettledHorizonMonths), usedSet);

        var voted = settled.Voting.Concat(recent.Voting).Concat(longRun.Voting).ToList().AsReadOnly();

        DimensionResult ResultOf(DimensionOutcome outcome, TrendDirection? recentDirection, ConfidenceLevel? confidence)
            => new(dimension, outcome, recentDirection, confidence, used.AsReadOnly(), setAside.AsReadOnly(),
                readAlongside)
            {
                Voted = voted,
                LongRunDirection = longRun.Carried,
                // The longest stretch that says what the long run carried. The longest of all can say something else: a
                // comparison over three years about the same, beside one over two years higher, carries higher.
                LongRunMonths = longRun.Voting
                    .Where(f => DirectionOf(f.Conclusion) == longRun.Carried)
                    .Select(f => (int?)f.HorizonMonths)
                    .Max()
            };

        if (!settled.IsEnough)
            return ResultOf(DimensionOutcome.NotEnoughToSay, null, null);

        if (settled.Carried is not { } direction)
        {
            // The recent and settled findings voted again together, each signal's weight leaning towards its shorter
            // horizons and a year-on-year comparison counting for less. Direction only: how much something swings is
            // judged against a year earlier by nature, so there is nothing more recent to lean on.
            if (dimension.Measure == DimensionMeasure.Direction
                && Tally.Of(votes.Where(f => f.HorizonMonths <= SettledHorizonMonths), usedSet, RecencyWeight,
                    LeaningScale).Carried is { } leaning)
                return ResultOf(OutcomeOf(leaning),
                        recent.Carried is { } recentTurn && recentTurn != leaning ? recentTurn : null,
                        ConfidenceLevel.FairlyConfident)
                    with
                    {
                        LeansOnRecent = true
                    };

            // Still pulling several ways, which says nothing about where the last few months went. Carrying the recent
            // direction through means a subject that is higher than a year ago, flat over the year and falling now says
            // the falling part rather than only that it cannot be summed up.
            return ResultOf(DimensionOutcome.Mixed, recent.Carried, null);
        }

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
        SignalConclusion.Rising or SignalConclusion.Higher or SignalConclusion.SwingingMore
            or SignalConclusion.DriftingUp or SignalConclusion.SteppedUp or SignalConclusion.AlwaysBelowZero
            => TrendDirection.Rising,
        SignalConclusion.Flat or SignalConclusion.AboutTheSame or SignalConclusion.AsSteady
            or SignalConclusion.NoDrift or SignalConclusion.NoStep or SignalConclusion.SometimesBelowZero
            => TrendDirection.Flat,
        SignalConclusion.Falling or SignalConclusion.Lower or SignalConclusion.Steadier
            or SignalConclusion.DriftingDown or SignalConclusion.SteppedDown or SignalConclusion.NeverBelowZero
            => TrendDirection.Falling,
        _ => throw new ArgumentOutOfRangeException(nameof(conclusion), conclusion, "Not a conclusion that points a way.")
    };

    /// <summary>
    /// Whether what a dimension came to is good news for it, bad news, or neither.
    /// </summary>
    /// <remarks>
    /// A dimension declares what counts as good news, and anything else is bad: savings falling is a loss whichever
    /// question asked.
    /// <para>
    /// Holding one level is the exception, and only where that is what is being judged. A level that did not move is
    /// neither welcome nor unwelcome, because the money did not go anywhere. A level that <i>did</i> move is judged the
    /// way any movement is, so fifteen hundred pounds more in savings reads as good news whatever shape the move took.
    /// </para>
    /// </remarks>
    public static bool? SentimentOf(DimensionResult result)
    {
        if (DirectionOf(result.Outcome) is not { } direction)
            return null;

        if (result.Dimension.Measure == DimensionMeasure.Settledness && direction == TrendDirection.Flat)
            return null;

        return result.Dimension.GoodNews.Contains(direction);
    }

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

    #region Reading a result

    /// <summary>
    /// A signal's findings about a dimension, from those that voted and those read alongside, at the horizon asked for or
    /// at every horizon, longest first.
    /// </summary>
    public static IEnumerable<SignalFinding> FindingsOf(DimensionResult result, string signalId, int? horizonMonths)
        => result.Used
            .Concat(result.Caveats)
            .Where(f => f.Signal.Id == signalId && (horizonMonths is null || f.HorizonMonths == horizonMonths))
            .OrderByDescending(f => f.HorizonMonths);

    /// <summary>
    /// A signal's finding about a dimension, where it concluded clearly enough to rely on: over the horizon asked for, or
    /// its longest. Null where there is no such finding.
    /// </summary>
    /// <remarks>A finding close to its line is no basis for naming a reading or giving a reason, so it is passed over.</remarks>
    public static SignalFinding? ClearFinding(DimensionResult result, string signalId, int? horizonMonths = null)
        => FindingsOf(result, signalId, horizonMonths)
            .FirstOrDefault(f => f.Confidence.Score >= MinimumConfidence);

    /// <summary>
    /// Which way a signal clearly pointed for a dimension: at the first of the horizons given where it did, or at its
    /// longest where none are given. Null where it pointed no way clearly.
    /// </summary>
    public static TrendDirection? ClearDirection(DimensionResult result, string signalId, params int[] horizonsMonths)
    {
        if (horizonsMonths.Length == 0)
            return ClearFinding(result, signalId) is { } longest ? DirectionOf(longest.Conclusion) : null;

        foreach (var horizon in horizonsMonths)
            if (ClearFinding(result, signalId, horizon) is { } finding)
                return DirectionOf(finding.Conclusion);

        return null;
    }

    /// <summary>
    /// The months that stood out for a dimension within its last few months, newest first. Empty where unusual months were
    /// not read alongside it, or none stood out.
    /// </summary>
    public static IReadOnlyList<FlaggedMonth> StoodOutWithin(DimensionResult result, int months)
        => FindingsOf(result, SignalIdDictionary.UnusualMonths, null).FirstOrDefault() is { } unusual
            ? unusual.FlaggedMonths
                .Where(f => f.Month > unusual.AsAt.AddMonths(-months))
                .OrderByDescending(f => f.Month)
                .ToList()
                .AsReadOnly()
            : [];

    /// <summary>
    /// Whether a dimension's recent change holds up over the months given, and where it does not, why.
    /// </summary>
    /// <remarks>
    /// A recent change is the raw direction over the last 3 months, or failing that the months given, where it clearly rose
    /// or fell. It holds where the smoothed direction agrees, the months one by one do not clearly go another way, and no
    /// month in that stretch stood out, tested in that order. One rule for the question that asks and the sentence that
    /// explains it, so a card cannot give one reason in its reading and another in its words.
    /// </remarks>
    public static RecentPersistence PersistenceOf(DimensionResult result, int months)
    {
        var raw = ClearDirection(result, SignalIdDictionary.Direction, RecentHorizonMonths, months);
        if (raw is null or TrendDirection.Flat)
            return RecentPersistence.NoChange;

        if (ClearDirection(result, SignalIdDictionary.SmoothedDirection, months) != raw)
            return RecentPersistence.FadesWhenSmoothed;

        if (ClearDirection(result, SignalIdDictionary.MonthlyMovement, months) is { } byMonth && byMonth != raw)
            return RecentPersistence.UnevenMonths;

        return StoodOutWithin(result, months).Count > 0
            ? RecentPersistence.RestsOnOneMonth
            : RecentPersistence.Holds;
    }

    /// <summary>
    /// How a dimension's last 3 months compare with its last 12, and whether that is good news for it.
    /// </summary>
    /// <remarks>
    /// Each stretch is read from the direction signal where it concluded clearly there, and otherwise from the dimension's
    /// recent change and direction. A turn to better or worse news is a change of momentum in itself. Heading the same way,
    /// the pace picks up or eases off by <see cref="PaceRatio"/>, from figures pointing the way each stretch went. One rule
    /// for the question that asks and the sentence that explains it, so a card cannot call momentum weakening while its
    /// words describe a subject holding its pace.
    /// </remarks>
    public static DimensionMomentum MomentumOf(DimensionResult result)
    {
        // A direction reached only by leaning on the recent months is the recent months' own, so it can stand in for them
        // but never for the longer run they are set against
        var recent = ClearDirection(result, SignalIdDictionary.Direction, RecentHorizonMonths)
                     ?? result.RecentDirection
                     ?? (result.LeansOnRecent ? DirectionOf(result.Outcome) : null);
        var longer = ClearDirection(result, SignalIdDictionary.Direction, SettledHorizonMonths)
                     ?? (result.LeansOnRecent ? null : DirectionOf(result.Outcome));

        if (recent is not { } now || longer is not { } before)
            return new DimensionMomentum(MomentumChange.Unclear, VerdictSentiment.Neutral, recent, longer, null, null);

        var recentPace = PaceOf(result, RecentHorizonMonths, now);
        var longerPace = PaceOf(result, SettledHorizonMonths, before);

        DimensionMomentum Momentum(MomentumChange change, VerdictSentiment sentiment)
            => new(change, sentiment, now, before, recentPace, longerPace);

        if (now != before)
            return Momentum(MomentumChange.Turned, (RankOf(result, now) - RankOf(result, before)) switch
            {
                > 0 => VerdictSentiment.Good,
                < 0 => VerdictSentiment.Bad,
                _ => VerdictSentiment.Neutral
            });

        // Holding steady over both has no pace to compare
        if (recentPace is not { } recentAmount || longerPace is not { } longerAmount)
            return Momentum(MomentumChange.Holding, VerdictSentiment.Neutral);

        var goodWay = RankOf(result, now) > 0;

        if (Math.Abs(recentAmount) > Math.Abs(longerAmount) * PaceRatio)
            return Momentum(MomentumChange.PickedUp, goodWay ? VerdictSentiment.Good : VerdictSentiment.Bad);

        return Math.Abs(recentAmount) * PaceRatio < Math.Abs(longerAmount)
            ? Momentum(MomentumChange.EasedOff, goodWay ? VerdictSentiment.Bad : VerdictSentiment.Good)
            : Momentum(MomentumChange.Holding, VerdictSentiment.Neutral);
    }

    #endregion

    // A stretch's average monthly movement where it moved, from the direction signal's finding there. Only one pointing the
    // way the stretch is read as going, since a figure pointing another way would compare, and read, as a pace it did not
    // have.
    private static decimal? PaceOf(DimensionResult result, int months, TrendDirection direction)
        => direction != TrendDirection.Flat
           && FindingsOf(result, SignalIdDictionary.Direction, months).FirstOrDefault() is { Change: { } change } finding
           && DirectionOf(finding.Conclusion) == direction
            ? change.Amount
            : null;

    // Worse news, holding, or better news for a dimension
    private static int RankOf(DimensionResult result, TrendDirection direction)
        => direction == TrendDirection.Flat ? 0 : result.Dimension.GoodNews.Contains(direction) ? 1 : -1;

    // Direction and comparison signals vote on which way a subject is heading, steadiness on how much it swings, drift
    // on whether it has crept one way across years, and level on where it stands. A signal with no weight never votes.
    private static bool CanVote(SignalDefinition signal, DimensionMeasure measure)
        => signal.Weight != SignalWeight.None && measure switch
        {
            DimensionMeasure.Steadiness => signal.Kind == SignalKind.Steadiness,
            // A step is not a creep, which is the whole premise of measuring drift, so it never votes on one. A question
            // wanting both reads the step alongside, where it can still turn one reading into another.
            DimensionMeasure.Drift => signal.Kind == SignalKind.Drift,
            DimensionMeasure.Settledness => signal.Kind == SignalKind.SharpChange,
            DimensionMeasure.Level => signal.Kind == SignalKind.Level,
            _ => signal.Kind is SignalKind.Direction or SignalKind.Comparison
        };

    // Where a mixed result leans on the recent months, how much of its signal's weight a finding takes: more the fewer
    // months it reaches back, so three months count four times what a year does and six months twice
    private static decimal RecencyWeight(SignalFinding finding)
        => (decimal)SettledHorizonMonths / finding.HorizonMonths;

    // Where a mixed result leans on the recent months, how much of its weight a signal keeps
    private static decimal LeaningScale(SignalDefinition signal)
        => signal.IsYearOnYear ? LeaningYearOnYearShare : 1;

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
        /// <param name="horizonWeight">
        /// How a signal's weight is shared between its horizons, relative to one another. Evenly where not given.
        /// </param>
        /// <param name="signalScale">How much of its weight each signal keeps. All of it where not given.</param>
        public static Tally Of(IEnumerable<SignalFinding> group, IReadOnlySet<SignalFinding> used,
            Func<SignalFinding, decimal>? horizonWeight = null, Func<SignalDefinition, decimal>? signalScale = null)
        {
            var findings = group.ToList();
            var voting = findings.Where(used.Contains).ToList().AsReadOnly();

            var shareOfHorizons = horizonWeight ?? (_ => 1);
            var kept = signalScale ?? (_ => 1);

            decimal SignalWeightOf(SignalDefinition signal) => (int)signal.Weight * kept(signal);

            // At full confidence, each signal in the group, voting or not, would carry its whole weight once, however
            // many horizons it measured over
            var possible = findings.GroupBy(f => f.Signal.Id).Sum(g => SignalWeightOf(g.First().Signal));

            // A signal's weight is shared between the horizons it voted at, so several overlapping views of one movement
            // carry one signal's weight between them rather than one each. Every horizon still votes, so where a signal's
            // own horizons disagree that disagreement is kept rather than resolved by picking one of them.
            var share = new Dictionary<SignalFinding, decimal>(ReferenceEqualityComparer.Instance);
            foreach (var signal in voting.GroupBy(f => f.Signal.Id))
            {
                var total = signal.Sum(shareOfHorizons);
                foreach (var finding in signal)
                    share[finding] = shareOfHorizons(finding) / total;
            }

            decimal WeightOf(SignalFinding finding) => finding.WeightedConfidence * kept(finding.Signal) * share[finding];

            // What the data behind the voting findings carries, however close to a line each sits
            var evidence = voting.Sum(f => SignalWeightOf(f.Signal) * share[f] * f.Confidence.DataScore);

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
