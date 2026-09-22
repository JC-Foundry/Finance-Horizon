using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Helpers.Verdicts;

/// <summary>
/// How verdicts read: every sentence and phrase an answer is written from.
/// </summary>
/// <remarks>
/// Fixed templates rather than generated text, so an answer can only say what its findings support. Nothing here uses a
/// word from the workings, such as signal, confidence score, weight or standard deviation. Movement is never called
/// saving or income, and what is owed on a card is never called spending.
/// </remarks>
public static class VerdictWording
{
    /// <summary>Opens an answer where only some of what it needs could be judged.</summary>
    public const string PartlyAnswered = "This can only be partly answered for now.";

    /// <summary>Opens an answer where what could be judged comes to no clear reading.</summary>
    public const string NoClearAnswer = "There is no clear answer yet.";

    /// <summary>Answers a question where nothing it could be answered from is being tracked.</summary>
    public const string NothingToJudge = "Nothing is being tracked yet that this could be answered from.";

    /// <summary>Said beside a finding that counted while sitting close to its line.</summary>
    public const string CloseToCall = "Close to call, so it counted for little";

    /// <summary>Answers a question that needs something the user has none of.</summary>
    public static string NotApplicable(SignalSubject subject)
        => $"You have no {NounOf(subject)} being tracked, so this cannot be answered yet.";

    #region Short answer

    /// <summary>The short answer's sentence about one dimension, or null where there is nothing to say about it.</summary>
    public static string? DimensionSentence(DimensionResult result)
    {
        var subject = SubjectOf(result.Dimension.Subject);
        var measure = result.Dimension.Measure;

        return result.Outcome switch
        {
            DimensionOutcome.Absent => null,
            // A long run reading says why in its own words. What stops it is almost never how much was recorded but
            // where the level moved, and telling someone with six years of records that there is not enough recorded is
            // both wrong and the opposite of what they need to hear.
            DimensionOutcome.NotEnoughToSay when measure is DimensionMeasure.Drift or DimensionMeasure.Settledness =>
                $"{Capitalise(NotEnoughReason(result)).TrimEnd('.')}.",
            DimensionOutcome.NotEnoughToSay =>
                $"There is not enough recorded yet to say {WhatCouldNotBeSaid(subject, measure)}: " +
                $"{Uncapitalise(NotEnoughReason(result))}.",
            DimensionOutcome.Mixed => $"{Capitalise(MixedClause(result, subject, measure))}.",
            _ => $"{Capitalise(ClauseFor(result, subject, measure))}."
        };
    }

    // How a dimension that reached a result reads, which the measure decides. Only a dimension judged on which way its
    // subject is heading has a framing, since the others each read one signal and have only one thing to say about it.
    private static string ClauseFor(DimensionResult result, Subject subject, DimensionMeasure measure)
        => measure switch
        {
            DimensionMeasure.Steadiness => SwingClause(result, subject),
            DimensionMeasure.Drift => DriftClause(result, subject),
            DimensionMeasure.Settledness => SettledClause(result, subject),
            DimensionMeasure.Level => LevelClause(result, subject),
            _ => FramedClause(result, subject)
        };

    // What can still be said where the findings carried nothing between them
    private static string MixedClause(DimensionResult result, Subject subject, DimensionMeasure measure)
        => measure switch
        {
            DimensionMeasure.Steadiness =>
                $"{subject.Phrase} {subject.Show} no clear change in how much {subject.TheySwing}",
            DimensionMeasure.Drift =>
                $"{subject.Phrase} {subject.Show} no clear direction across the years",
            DimensionMeasure.Settledness =>
                $"it is not clear whether {subject.Phrase} {subject.Have} held one level",
            DimensionMeasure.Level =>
                $"it is not clear how often {subject.Phrase} {subject.Have} been below zero",
            _ => $"{subject.Phrase} {subject.Show} no clear direction{MixedQualifier(result, subject)}"
        };

    /// <summary>
    /// What can still be said about a subject whose findings carried no direction between them.
    /// </summary>
    /// <remarks>
    /// Where the question asks about something more particular than which way things are heading, that particular thing
    /// may well have been read clearly even though nothing carried the vote. Saying it is both honest and the difference
    /// between nine questions printing one sentence and nine questions answering what they asked.
    /// </remarks>
    private static string MixedQualifier(DimensionResult result, Subject subject)
    {
        if (result.Dimension.Framing == DimensionFraming.Direction)
            return RecentClause(result, subject);

        var framed = FramedClause(result, subject);

        // A framing that could not read what it wanted falls back to the direction, which here says nothing new
        if (framed == DirectionClause(result, subject))
            return RecentClause(result, subject);

        // A framed clause opens with the subject, which has already been named by the half of the sentence before this
        // one: "your savings show no clear direction, though your savings are set to hold steady" names them twice.
        var clause = framed.StartsWith(subject.Phrase, StringComparison.Ordinal)
            ? string.Concat(subject.IsPlural ? "they" : "it", framed.AsSpan(subject.Phrase.Length))
            : framed;

        return $", though {clause}";
    }

    #region Framings

    // What the question asked about, spoken from the findings already behind the result. A framing that cannot read
    // what it needs falls back to the plain direction rather than saying something the data does not support.
    private static string FramedClause(DimensionResult result, Subject subject)
        => result.Dimension.Framing switch
        {
            DimensionFraming.AgainstPrevious => AgainstClause(result, subject, SignalIdDictionary.PeriodComparison,
                lastYear: false),
            DimensionFraming.AgainstLastYear => AgainstClause(result, subject, SignalIdDictionary.SameMonthsLastYear,
                lastYear: true),
            DimensionFraming.Pace => PaceClause(result, subject),
            DimensionFraming.Projection => ProjectionClause(result, subject),
            DimensionFraming.Persistence => PersistenceClause(result, subject),
            _ => DirectionClause(result, subject)
        };

    // One stretch against another, said as a standing rather than as a movement. The stretch is named from the finding
    // that was actually read, so the sentence cannot claim a horizon the comparison did not use.
    private static string AgainstClause(DimensionResult result, Subject subject, string signalId, bool lastYear)
    {
        if (FindingFor(result, signalId, result.Dimension.FramingMonths) is not { } finding)
            return DirectionClause(result, subject);

        var stretch = lastYear ? "this time last year" : $"in the {finding.HorizonMonths} months before";

        return finding.Conclusion switch
        {
            SignalConclusion.Higher => $"{subject.Phrase} {subject.Are} higher than {stretch}",
            SignalConclusion.Lower => $"{subject.Phrase} {subject.Are} lower than {stretch}",
            SignalConclusion.AboutTheSame => $"{subject.Phrase} {subject.Are} much as {subject.TheyWere} {stretch}",
            _ => DirectionClause(result, subject)
        };
    }

    // The recent months against the year, spoken from the comparison the momentum question judges, so its words say why
    // momentum improved or weakened. Two bare figures once did not: a steady year quoted beside a falling quarter read as
    // two amounts moving the same way, and a steady quarter quoted at twice a steady year read as picking up. A stretch
    // that held steady therefore gives no figure, since it moved no more than it usually swings.
    private static string PaceClause(DimensionResult result, Subject subject)
    {
        // Unclear, where one of the stretches could not be read
        if (VerdictAnalysis.MomentumOf(result) is not { Recent: { } recent, Longer: { } longer } momentum)
            return DirectionClause(result, subject);

        var recentStretch = $"over the last {VerdictAnalysis.RecentHorizonMonths} months";
        var longerStretch = $"over the last {VerdictAnalysis.SettledHorizonMonths}";
        var paces = momentum is { RecentPerMonth: { } now, LongerPerMonth: { } before }
            ? $": by about {Math.Abs(now):C} a month {recentStretch}, against {Math.Abs(before):C} {longerStretch}"
            : null;

        return momentum.Change switch
        {
            MomentumChange.Turned =>
                $"{subject.Phrase} {subject.Have} {PastTenseOf(recent)}{ByAbout(momentum.RecentPerMonth)} " +
                $"{recentStretch}, after {ContinuousOf(longer)}{ByAbout(momentum.LongerPerMonth)} {longerStretch}",
            MomentumChange.PickedUp =>
                $"{subject.Phrase} {subject.Have} been {ContinuousOf(recent)} faster{paces}",
            MomentumChange.EasedOff =>
                $"{subject.Phrase} {subject.Have} been {ContinuousOf(recent)} more slowly{paces}",
            // Holding: at a similar pace where both stretches moved and gave a figure, or otherwise the same way over both
            _ when paces is not null =>
                $"{subject.Phrase} {subject.Have} kept {ContinuousOf(recent)} at a similar pace{paces}",
            _ when recent == TrendDirection.Flat =>
                $"{subject.Phrase} {subject.Have} held steady both {recentStretch} and {longerStretch}",
            _ => $"{subject.Phrase} {subject.Have} kept {ContinuousOf(recent)} both {recentStretch} and {longerStretch}"
        };
    }

    // How far a month a stretch moved, where it gives a figure. The verb beside it already says which way.
    private static string ByAbout(decimal? perMonth)
        => perMonth is { } amount ? $" by about {Math.Abs(amount):C} a month" : string.Empty;

    private static string ProjectionClause(DimensionResult result, Subject subject)
    {
        var projected = FindingFor(result, SignalIdDictionary.ProjectedDirection, result.Dimension.FramingMonths);

        return projected?.Conclusion switch
        {
            SignalConclusion.Rising => $"{subject.Phrase} {subject.Are} set to rise over the months ahead",
            SignalConclusion.Falling => $"{subject.Phrase} {subject.Are} set to fall over the months ahead",
            SignalConclusion.Flat => $"{subject.Phrase} {subject.Are} set to hold steady over the months ahead",
            _ => DirectionClause(result, subject)
        };
    }

    // Whether what moved recently holds up over the months the question judges, and where it does not, the reason the
    // question itself came to. Reading the smoothed direction at its longest instead once told a reader a change did not
    // survive smoothing when it had, and the months going both ways were the real reason.
    private static string PersistenceClause(DimensionResult result, Subject subject)
    {
        if (result.Dimension.FramingMonths is not { } months)
            return DirectionClause(result, subject);

        var change = $"the recent change in {subject.Phrase}";

        return VerdictAnalysis.PersistenceOf(result, months) switch
        {
            RecentPersistence.NoChange => $"nothing in {subject.Phrase} has moved enough lately to call it either way",
            RecentPersistence.FadesWhenSmoothed => $"{change} does not survive smoothing",
            RecentPersistence.UnevenMonths => $"{change} was not steady from month to month",
            RecentPersistence.RestsOnOneMonth => $"{change} rests on a month that stood out",
            _ => $"{change} is still there once the month-to-month noise is smoothed away"
        };
    }

    // A signal's finding about a dimension, at the horizon asked for or its longest, whether it voted or was read
    // alongside. Only one that concluded something, since a framing has nothing to say about one that did not.
    private static SignalFinding? FindingFor(DimensionResult result, string signalId, int? months)
        => result.Used
            .Concat(result.Caveats)
            .Where(f => f.Signal.Id == signalId && f.IsConclusive && (months is null || f.HorizonMonths == months))
            .MaxBy(f => f.HorizonMonths);

    #endregion

    /// <summary>
    /// The months that stood out for one subject, or null where none did.
    /// </summary>
    /// <remarks>
    /// Shown with the subject in the detailed report rather than in the short answer. Gathered across every subject into
    /// one sentence, it was the same sentence on five cards and told the reader nothing about the question they were
    /// looking at.
    /// </remarks>
    public static string? StoodOutLine(DimensionResult result)
    {
        var unusual = result.Caveats
            .Where(f => f.Conclusion == SignalConclusion.SomeUnusualMonths)
            .MaxBy(f => f.HorizonMonths);

        if (unusual is null || unusual.FlaggedMonths.Count == 0)
            return null;

        var months = unusual.FlaggedMonths
            .Select(f => f.Month)
            .Order()
            .Select(m => m.ToString(ReportTooltips.MonthFormat));

        return $"Months that stood out: {ListOf(months)}";
    }

    private static string WhatCouldNotBeSaid(Subject subject, DimensionMeasure measure) => measure switch
    {
        DimensionMeasure.Steadiness => $"whether {subject.Phrase} {subject.Are} steadier than {subject.TheyWere}",
        DimensionMeasure.Drift => $"which way {subject.Phrase} {subject.Have} gone across the years",
        DimensionMeasure.Settledness => $"whether {subject.Phrase} {subject.Have} held one level",
        DimensionMeasure.Level => $"how often {subject.Phrase} {subject.Have} been below zero",
        _ => $"which way {subject.Phrase} {subject.Are} heading"
    };

    // How a dimension judged on the long run reads: a creep too small for any single month to show
    private static string DriftClause(DimensionResult result, Subject subject)
    {
        var confident = result.Confidence == ConfidenceLevel.Confident;
        var perYear = YearlyFigureOf(result);
        var amount = perYear is { } figure ? $", by about {Math.Abs(figure):C} a year" : string.Empty;

        return VerdictAnalysis.DirectionOf(result.Outcome) switch
        {
            TrendDirection.Rising => confident
                ? $"{subject.Phrase} {subject.Have} crept up across the years{amount}"
                : $"{subject.Phrase} {subject.Appear} to have crept up across the years{amount}",
            TrendDirection.Falling => confident
                ? $"{subject.Phrase} {subject.Have} crept down across the years{amount}"
                : $"{subject.Phrase} {subject.Appear} to have crept down across the years{amount}",
            _ => $"{subject.Phrase} {subject.Have} not crept either way across the years"
        };
    }

    // How a dimension judged on whether the ground moved reads, naming the month it moved
    private static string SettledClause(DimensionResult result, Subject subject)
    {
        var step = result.Used
            .Where(f => f.Signal.Id == SignalIdDictionary.SharpChange && f.IsConclusive)
            .SelectMany(f => f.FlaggedMonths)
            .MaxBy(f => Math.Abs(f.Change));

        var when = step is null
            ? string.Empty
            : $" around {step.Month.ToString(ReportTooltips.MonthFormat)}, by about {Math.Abs(step.Change):C},";

        return VerdictAnalysis.DirectionOf(result.Outcome) switch
        {
            TrendDirection.Rising => $"{subject.Phrase} moved up to a new level{when} and stayed there",
            TrendDirection.Falling => $"{subject.Phrase} moved down to a new level{when} and stayed there",
            _ => $"{subject.Phrase} {subject.Have} held one level across the years"
        };
    }

    // How a dimension judged on where its subject stands reads, as how often rather than how far
    private static string LevelClause(DimensionResult result, Subject subject)
    {
        var below = result.Used
            .Where(f => f.Signal.Id == SignalIdDictionary.Overdrawn && f.IsConclusive)
            .MaxBy(f => f.HorizonMonths);

        var months = below is null ? string.Empty : $" of the last {below.HorizonMonths} months";

        return VerdictAnalysis.DirectionOf(result.Outcome) switch
        {
            TrendDirection.Rising => $"{subject.Phrase} {subject.Have} been below zero in every one{months}",
            TrendDirection.Flat => $"{subject.Phrase} dip below zero in some{months}",
            _ => $"{subject.Phrase} {subject.Have} stayed above zero throughout"
        };
    }

    // The figure behind a long run result, which is measured across a year rather than across a month
    private static decimal? YearlyFigureOf(DimensionResult result)
        => result.Used
            .Where(f => f.Change is { Unit: SignalChangeUnit.PerYear })
            .OrderByDescending(f => f.HorizonMonths)
            .FirstOrDefault()?.Change?.Amount;

    // How a dimension that reached a direction reads, confident or not, with a figure where one plainly fits
    private static string DirectionClause(DimensionResult result, Subject subject)
    {
        // Always known here, since only a result with a direction is written as a clause
        var direction = VerdictAnalysis.DirectionOf(result.Outcome) ?? TrendDirection.Flat;
        var verb = PastTenseOf(direction);

        var opening = result.Confidence == ConfidenceLevel.Confident
            ? $"{subject.Phrase} {subject.Have} {verb}"
            : $"{subject.Phrase} {subject.Appear} to have {verb}";

        var headline = HeadlineOf(result);
        var amount = headline.PerMonth is { } perMonth
            ? $" by about {Math.Abs(perMonth):C} a month"
            : string.Empty;

        var recent = RecentClause(result, subject);
        var leaning = LeaningClause(result, subject, direction) is { } clause
            ? $"{(recent.Length == 0 ? ", though" : ", and")} {clause}"
            : string.Empty;

        return $"{opening}{amount} over the last {headline.Months} months{recent}{leaning}";
    }

    /// <summary>
    /// The figure a dimension's direction is described by, and the stretch of months it is read over.
    /// </summary>
    /// <remarks>
    /// One figure for a subject wherever it is described, so the short answer on every card and the trend tile above them
    /// all quote the same amount over the same months. Every question votes the same signals, so the finding this settles
    /// on is the same one each time.
    /// </remarks>
    public static DirectionHeadline HeadlineOf(DimensionResult result)
    {
        var direction = VerdictAnalysis.DirectionOf(result.Outcome) ?? TrendDirection.Flat;
        var headline = HeadlineFindingOf(result, direction);
        var months = headline?.HorizonMonths
                     ?? (result.LeansOnRecent ? LeaningHorizonOf(result, direction) : LongestHorizonOf(result));

        return new DirectionHeadline(
            direction != TrendDirection.Flat && headline?.Change is { } change ? change.Amount : null,
            months);
    }

    // Why a direction reached only by leaning on the recent months is not the whole story: what the year-ago comparison
    // says where it points another way, or otherwise that the longer run did not settle. Null for any other result.
    private static string? LeaningClause(DimensionResult result, Subject subject, TrendDirection direction)
    {
        if (!result.LeansOnRecent)
            return null;

        var yearAgo = result.Used
            .Where(f => f.Signal.IsYearOnYear)
            .MaxBy(f => f.HorizonMonths);

        if (yearAgo is null || VerdictAnalysis.DirectionOf(yearAgo.Conclusion) == direction)
            return "the longer run is less clear";

        return VerdictAnalysis.DirectionOf(yearAgo.Conclusion) switch
        {
            TrendDirection.Rising => $"{subject.TheyAre} still higher than this time last year",
            TrendDirection.Falling => $"{subject.TheyAre} still lower than this time last year",
            _ => $"{subject.TheyAre} much as {subject.TheyWere} this time last year"
        };
    }

    // What the last few months did, where they carry a direction of their own. Said whether or not the longer run
    // settled on one, since a subject pulling several ways over the year has still gone somewhere lately.
    private static string RecentClause(DimensionResult result, Subject subject)
        => result.RecentDirection is { } recent
            ? $", though {subject.TheyAppear} to have {PastTenseOf(recent)} over the last " +
              $"{VerdictAnalysis.RecentHorizonMonths} months"
            : string.Empty;

    // How a dimension judged on how much it swings reads, against the same months a year earlier
    private static string SwingClause(DimensionResult result, Subject subject)
    {
        var confident = result.Confidence == ConfidenceLevel.Confident;

        return VerdictAnalysis.DirectionOf(result.Outcome) switch
        {
            TrendDirection.Rising => confident
                ? $"{subject.Phrase} {subject.Are} swinging more than a year ago"
                : $"{subject.Phrase} {subject.Appear} to be swinging more than a year ago",
            TrendDirection.Falling => confident
                ? $"{subject.Phrase} {subject.Are} steadier than a year ago"
                : $"{subject.Phrase} {subject.Appear} to be steadier than a year ago",
            _ => confident
                ? $"{subject.Phrase} {subject.Swing} about as much as a year ago"
                : $"{subject.Phrase} {subject.Appear} to swing about as much as a year ago"
        };
    }

    // The longer run's average monthly movement where one points the dimension's way, since a month's movement reads
    // plainly. The longest horizon first, then the weightiest signal. A result that leaned on the recent months may take
    // its figure from them, since that is where its direction came from.
    private static SignalFinding? HeadlineFindingOf(DimensionResult result, TrendDirection direction)
        => result.Used
            .Where(f => (IsSettled(f.HorizonMonths)
                         || (result.LeansOnRecent && f.HorizonMonths <= VerdictAnalysis.RecentHorizonMonths))
                        && f.Change is { Unit: SignalChangeUnit.PerMonth }
                        && VerdictAnalysis.DirectionOf(f.Conclusion) == direction)
            .OrderByDescending(f => f.HorizonMonths)
            .ThenByDescending(f => f.Signal.Weight)
            .FirstOrDefault();

    private static int LongestHorizonOf(DimensionResult result)
        => result.Used
            .Select(f => f.HorizonMonths)
            .Where(IsSettled)
            .DefaultIfEmpty(VerdictAnalysis.RecentHorizonMonths)
            .Max();

    // The longest stretch that points the way a result leaning on the recent months went. The longest of all would name a
    // year that did not settle on it.
    private static int LeaningHorizonOf(DimensionResult result, TrendDirection direction)
        => result.Used
            .Where(f => f.HorizonMonths <= VerdictAnalysis.SettledHorizonMonths
                        && VerdictAnalysis.DirectionOf(f.Conclusion) == direction)
            .Select(f => f.HorizonMonths)
            .DefaultIfEmpty(VerdictAnalysis.RecentHorizonMonths)
            .Max();

    // The stretch a dimension's direction is taken from, so a sentence about where things are heading cannot quote a
    // figure from a comparison reaching years further back than the direction it is describing
    private static bool IsSettled(int months)
        => months > VerdictAnalysis.RecentHorizonMonths && months <= VerdictAnalysis.SettledHorizonMonths;

    /// <summary>
    /// A sentence about the years behind the settled run, where they point a different way from it. Null otherwise.
    /// </summary>
    /// <remarks>
    /// Said only where it differs, since a long run agreeing with the settled one adds nothing a reader does not already
    /// have. It never decides a reading: it says what the years before the recent ones look like, no more.
    /// </remarks>
    public static string? LongRunSentence(DimensionResult result)
    {
        if (result.LongRunDirection is not { } longRun || result.LongRunMonths is not { } months
            || !result.HasDirection || VerdictAnalysis.DirectionOf(result.Outcome) == longRun)
            return null;

        var comparison = longRun switch
        {
            TrendDirection.Rising => "higher than",
            TrendDirection.Falling => "lower than",
            _ => null
        };

        if (comparison is null)
            return null;

        var subject = SubjectOf(result.Dimension.Subject);
        var stretch = StretchOf(months);

        return $"Over {stretch} {subject.Phrase} {subject.Are} {comparison} " +
               $"{stretch.Replace("the last ", "the ")} before.";
    }

    // Why the weightiest finding set aside could not count, as the likeliest reason there is not enough to say
    private static string NotEnoughReason(DimensionResult result)
        => result.SetAside
            .OrderByDescending(s => s.Finding.Signal.Weight)
            .ThenByDescending(s => s.Finding.HorizonMonths)
            .FirstOrDefault() is { } setAside
            ? SetAsideLine(setAside)
            : "Not enough has been recorded";

    #endregion

    #region Detailed report

    /// <summary>What a dimension came to, such as "Rising, confident" or "Not enough to say".</summary>
    public static string ResultOf(DimensionResult result)
    {
        if (VerdictAnalysis.DirectionOf(result.Outcome) is not { } direction)
            return result.Outcome switch
            {
                DimensionOutcome.Absent => "None being tracked",
                DimensionOutcome.Mixed => "No clear direction",
                _ => "Not enough to say"
            };

        var measure = result.Dimension.Measure;
        var words = $"{WordFor(direction, measure)}, " +
                    (result.Confidence == ConfidenceLevel.Confident ? "confident" : "fairly confident");

        if (result.LeansOnRecent)
            words += ", going by the recent months";

        return result.RecentDirection is { } recent
            ? $"{words}, recently {WordFor(recent, measure).ToLowerInvariant()}"
            : words;
    }

    /// <summary>
    /// The design system tone an answer is shown in: success where it is good news, danger where it is bad, and primary
    /// where it is neither or the question could not be settled.
    /// </summary>
    /// <remarks>
    /// A component class from the design system, which ships in the bundle whole, so it is safe to build from an answer.
    /// A colour utility would not be: Tailwind generates those from the markup it scans, and it does not scan C#.
    /// </remarks>
    public static string ToneOf(VerdictSentiment sentiment) => sentiment switch
    {
        VerdictSentiment.Good => "success",
        VerdictSentiment.Bad => "danger",
        _ => "primary"
    };

    /// <summary>
    /// The design system tone a result is shown in: success where its direction is good news for the question, danger
    /// where it is not, and secondary where it has no direction.
    /// </summary>
    public static string ToneOf(DimensionResult result) => VerdictAnalysis.SentimentOf(result) switch
    {
        true => "success",
        false => "danger",
        _ => "secondary"
    };

    /// <summary>What a finding concluded, in a word or two.</summary>
    public static string ConclusionOf(SignalConclusion conclusion) => conclusion switch
    {
        SignalConclusion.Rising => "Rising",
        SignalConclusion.Flat => "Steady",
        SignalConclusion.Falling => "Falling",
        SignalConclusion.Higher => "Higher",
        SignalConclusion.AboutTheSame => "About the same",
        SignalConclusion.Lower => "Lower",
        SignalConclusion.Steadier => "Steadier",
        SignalConclusion.AsSteady => "As steady",
        SignalConclusion.SwingingMore => "Swinging more",
        SignalConclusion.NoUnusualMonths => "Nothing unusual",
        SignalConclusion.SomeUnusualMonths => "Some months stood out",
        SignalConclusion.DriftingUp => "Creeping up",
        SignalConclusion.NoDrift => "Not creeping",
        SignalConclusion.DriftingDown => "Creeping down",
        SignalConclusion.SteppedUp => "Stepped up",
        SignalConclusion.NoStep => "No step",
        SignalConclusion.SteppedDown => "Stepped down",
        SignalConclusion.AlwaysBelowZero => "Below zero throughout",
        SignalConclusion.SometimesBelowZero => "Below zero at times",
        SignalConclusion.NeverBelowZero => "Never below zero",
        _ => "Not enough to say"
    };

    /// <summary>
    /// How far back a finding looked, or, for a signal that reads the long run through an average, what it read it
    /// through.
    /// </summary>
    /// <remarks>
    /// A drift signal's horizon carries the size of the window it averages over rather than how far back it looks, since
    /// that is what the framework shares its weight across. Saying "over the last 6 months" for a reading of five years
    /// would be plainly wrong, so it says what it actually did.
    /// </remarks>
    public static string HorizonOf(SignalFinding finding)
        => finding.Signal.Kind == SignalKind.Drift
            ? $"Through a {finding.HorizonMonths} month average"
            : $"Over {StretchOf(finding.HorizonMonths)}";

    /// <summary>A stretch of months as a reader would say it, such as "the last 12 months" or "the last 3 years".</summary>
    public static string StretchOf(int months)
        => months > MonthsInYear && months % MonthsInYear == 0
            ? $"the last {months / MonthsInYear} years"
            : $"the last {months} months";

    private const int MonthsInYear = 12;

    /// <summary>Why a finding could not count, in what it means rather than how it was measured.</summary>
    public static string SetAsideLine(SetAsideFinding setAside)
    {
        var finding = setAside.Finding;

        if (setAside.Reason == SetAsideReason.NotEnoughToSay)
            return finding.Details.FirstOrDefault()?.TrimEnd('.') ?? "Not enough has been recorded";

        return finding.Confidence.WeakestData switch
        {
            ConfidenceComponent.Coverage => "Not every month was recorded",
            ConfidenceComponent.Length => "There is not enough history yet",
            ConfidenceComponent.Comparability => "Not every account was being tracked across all of these months",
            _ => finding.Evidence.LatestMonth is { } latest
                ? $"The latest figures are from {latest.ToString(ReportTooltips.MonthFormat)}"
                : "There are no recent figures"
        };
    }

    /// <summary>Something left out of a finding, and why.</summary>
    public static string LeftOutLine(SignalExclusion exclusion) => exclusion.Reason switch
    {
        SignalExclusionReason.Closed => $"{exclusion.Name} is closed, so it is left out",
        SignalExclusionReason.NothingRecorded => $"{exclusion.Name} has nothing recorded yet",
        SignalExclusionReason.StartedLater => $"{exclusion.Name} was first recorded after these months",
        _ => $"{exclusion.Name} was not recorded in these months"
    };

    #endregion

    #region Trend tiles

    /// <summary>A tile's direction in a word or a few, such as "Falling" or "No clear direction".</summary>
    public static string TileWord(DimensionResult result)
        => VerdictAnalysis.DirectionOf(result.Outcome) is { } direction
            ? WordFor(direction, result.Dimension.Measure)
            : result.Outcome == DimensionOutcome.Mixed
                ? "No clear direction"
                : "Not enough history yet";

    /// <summary>
    /// A tile's figure: the same movement over the same months the short answer quotes, or only the months where it holds
    /// steady. Null where no direction was reached.
    /// </summary>
    public static string? TileFigure(DimensionResult result)
    {
        if (!result.HasDirection)
            return null;

        // A tile takes its figure from what its measure actually read. Drift is measured across years and settledness
        // at the month the level moved, so neither can borrow the monthly movement a direction tile quotes.
        switch (result.Dimension.Measure)
        {
            case DimensionMeasure.Drift:
                return YearlyFigureOf(result) is { } perYear
                    ? $"{ReportTooltips.Signed(perYear)} a year over the last {DriftYears} years"
                    : $"Over the last {DriftYears} years";

            case DimensionMeasure.Settledness:
                var step = result.Used
                    .Where(f => f.Signal.Id == SignalIdDictionary.SharpChange && f.IsConclusive)
                    .SelectMany(f => f.FlaggedMonths)
                    .MaxBy(f => Math.Abs(f.Change));

                return step is null
                    ? $"Over the last {DriftYears} years"
                    : $"{ReportTooltips.Signed(step.Change)} around {step.Month.ToString(ReportTooltips.MonthFormat)}";

            case DimensionMeasure.Level:
                var below = result.Used
                    .Where(f => f.Signal.Id == SignalIdDictionary.Overdrawn && f.IsConclusive)
                    .MaxBy(f => f.HorizonMonths);

                return below is null ? null : $"Over the last {below.HorizonMonths} months";
        }

        var headline = HeadlineOf(result);

        return headline.PerMonth is { } perMonth
            ? $"{ReportTooltips.Signed(perMonth)} a month over the last {headline.Months} months"
            : $"Over the last {headline.Months} months";
    }

    /// <summary>How many years the long run readings look back over, which their tiles name.</summary>
    private const int DriftYears = 5;

    /// <summary>
    /// What a tile says beneath its figure about how its direction was reached, or null where there is nothing to add.
    /// </summary>
    /// <remarks>
    /// A direction reached by leaning on the recent months says so, as the short answer does. Otherwise a recent turn is
    /// said, whether or not the longer run settled on a direction.
    /// </remarks>
    public static string? TileNote(DimensionResult result)
        => result.LeansOnRecent
            ? "Going by the recent months"
            : result.RecentDirection is { } recent
                ? $"Recently {WordFor(recent, result.Dimension.Measure).ToLowerInvariant()}"
                : null;

    #endregion

    #region Words

    // How a subject reads in a sentence, and the verbs that agree with it
    private sealed record Subject(string Phrase, bool IsPlural)
    {
        public string Have => IsPlural ? "have" : "has";
        public string Are => IsPlural ? "are" : "is";
        public string Show => IsPlural ? "show" : "shows";
        public string Appear => IsPlural ? "appear" : "appears";
        public string Swing => IsPlural ? "swing" : "swings";
        public string TheyAppear => IsPlural ? "they appear" : "it appears";
        public string TheyAre => IsPlural ? "they are" : "it is";
        public string TheySwing => IsPlural ? "they swing" : "it swings";
        public string TheyWere => IsPlural ? "they were" : "it was";
    }

    private static Subject SubjectOf(SignalSubject subject) => subject switch
    {
        SignalSubject.Savings => new Subject("your savings", true),
        SignalSubject.Debit => new Subject("your current accounts", true),
        SignalSubject.Credit => new Subject("what you owe on cards", false),
        SignalSubject.RecurringPayments => new Subject("your recurring payments", true),
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, "Not a subject an answer can describe.")
    };

    // What the user has none of, where a question needs it
    private static string NounOf(SignalSubject subject) => subject switch
    {
        SignalSubject.Savings => "savings accounts",
        SignalSubject.Debit => "current accounts",
        SignalSubject.Credit => "credit cards",
        SignalSubject.RecurringPayments => "recurring payments",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, "Not a subject an answer can describe.")
    };

    private static string PastTenseOf(TrendDirection direction) => direction switch
    {
        TrendDirection.Rising => "grown",
        TrendDirection.Falling => "fallen",
        _ => "held steady"
    };

    private static string ContinuousOf(TrendDirection direction) => direction switch
    {
        TrendDirection.Rising => "growing",
        TrendDirection.Falling => "falling",
        _ => "holding steady"
    };

    private static string WordFor(TrendDirection direction, DimensionMeasure measure) => (measure, direction) switch
    {
        (DimensionMeasure.Steadiness, TrendDirection.Rising) => "Swinging more",
        (DimensionMeasure.Steadiness, TrendDirection.Falling) => "Steadier",
        (DimensionMeasure.Steadiness, _) => "As steady",
        (DimensionMeasure.Drift, TrendDirection.Rising) => "Creeping up",
        (DimensionMeasure.Drift, TrendDirection.Falling) => "Creeping down",
        (DimensionMeasure.Drift, _) => "Not creeping",
        (DimensionMeasure.Settledness, TrendDirection.Rising) => "Stepped up",
        (DimensionMeasure.Settledness, TrendDirection.Falling) => "Stepped down",
        (DimensionMeasure.Settledness, _) => "Settled",
        (DimensionMeasure.Level, TrendDirection.Rising) => "Below zero throughout",
        (DimensionMeasure.Level, TrendDirection.Falling) => "Never below zero",
        (DimensionMeasure.Level, _) => "Below zero at times",
        (_, TrendDirection.Rising) => "Rising",
        (_, TrendDirection.Falling) => "Falling",
        _ => "Steady"
    };

    // One, one and two, or one, two and three
    private static string ListOf(IEnumerable<string> items)
    {
        var all = items.ToList();
        return all.Count <= 1
            ? string.Join(string.Empty, all)
            : $"{string.Join(", ", all.Take(all.Count - 1))} and {all[^1]}";
    }

    private static string Capitalise(string text)
        => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    private static string Uncapitalise(string text)
        => text.Length == 0 ? text : char.ToLowerInvariant(text[0]) + text[1..];

    #endregion
}
