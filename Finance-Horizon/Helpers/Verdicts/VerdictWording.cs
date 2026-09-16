using Finance_Horizon.Enums;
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
        var bySwing = result.Dimension.Measure == DimensionMeasure.Steadiness;

        return result.Outcome switch
        {
            DimensionOutcome.Absent => null,
            DimensionOutcome.NotEnoughToSay =>
                $"There is not enough recorded yet to say {WhatCouldNotBeSaid(subject, bySwing)}: " +
                $"{Uncapitalise(NotEnoughReason(result))}.",
            DimensionOutcome.Mixed => bySwing
                ? $"{Capitalise(subject.Phrase)} {subject.Show} no clear change in how much {subject.TheySwing}."
                : $"{Capitalise(subject.Phrase)} {subject.Show} no clear direction" +
                  $"{MixedQualifier(result, subject)}.",
            _ => $"{Capitalise(bySwing ? SwingClause(result, subject) : FramedClause(result, subject))}."
        };
    }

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

    // The two figures rather than a judgement about them, so this cannot drift from the question that judges momentum
    private static string PaceClause(DimensionResult result, Subject subject)
    {
        var recent = FindingFor(result, SignalIdDictionary.Direction, VerdictAnalysis.RecentHorizonMonths);
        var longer = FindingFor(result, SignalIdDictionary.Direction, VerdictAnalysis.SettledHorizonMonths);

        if (recent?.Change is not { } now || longer?.Change is not { } before)
            return DirectionClause(result, subject);

        return $"{subject.Phrase} moved {Math.Abs(now.Amount):C} a month over the last " +
               $"{VerdictAnalysis.RecentHorizonMonths} months, against {Math.Abs(before.Amount):C} over the last " +
               $"{VerdictAnalysis.SettledHorizonMonths}";
    }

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

    // Whether what moved recently is still there once the month-to-month noise is smoothed away
    private static string PersistenceClause(DimensionResult result, Subject subject)
    {
        var raw = FindingFor(result, SignalIdDictionary.Direction, VerdictAnalysis.RecentHorizonMonths)
                  ?? FindingFor(result, SignalIdDictionary.Direction, null);
        var smoothed = FindingFor(result, SignalIdDictionary.SmoothedDirection, null);

        if (raw is null || VerdictAnalysis.DirectionOf(raw.Conclusion) == TrendDirection.Flat)
            return $"nothing in {subject.Phrase} has moved enough lately to call it either way";

        if (smoothed is null)
            return DirectionClause(result, subject);

        return VerdictAnalysis.DirectionOf(smoothed.Conclusion) == VerdictAnalysis.DirectionOf(raw.Conclusion)
            ? $"the recent change in {subject.Phrase} is still there once the month-to-month noise is smoothed away"
            : $"the recent change in {subject.Phrase} does not survive smoothing";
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

    private static string WhatCouldNotBeSaid(Subject subject, bool bySwing) => bySwing
        ? $"whether {subject.Phrase} {subject.Are} steadier than {subject.TheyWere}"
        : $"which way {subject.Phrase} {subject.Are} heading";

    // How a dimension that reached a direction reads, confident or not, with a figure where one plainly fits
    private static string DirectionClause(DimensionResult result, Subject subject)
    {
        // Always known here, since only a result with a direction is written as a clause
        var direction = VerdictAnalysis.DirectionOf(result.Outcome) ?? TrendDirection.Flat;
        var verb = PastTenseOf(direction);

        var opening = result.Confidence == ConfidenceLevel.Confident
            ? $"{subject.Phrase} {subject.Have} {verb}"
            : $"{subject.Phrase} {subject.Appear} to have {verb}";

        var headline = HeadlineOf(result, direction);
        var months = headline?.HorizonMonths ?? LongestHorizonOf(result);
        var amount = direction != TrendDirection.Flat && headline?.Change is { } change
            ? $" by about {Math.Abs(change.Amount):C} a month"
            : string.Empty;

        return $"{opening}{amount} over the last {months} months{RecentClause(result, subject)}";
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
    // plainly. The longest horizon first, then the weightiest signal.
    private static SignalFinding? HeadlineOf(DimensionResult result, TrendDirection direction)
        => result.Used
            .Where(f => IsSettled(f.HorizonMonths)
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
    public static string ToneOf(DimensionResult result)
        => VerdictAnalysis.DirectionOf(result.Outcome) is { } direction
            ? result.Dimension.GoodNews.Contains(direction) ? "success" : "danger"
            : "secondary";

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
        _ => "Not enough to say"
    };

    /// <summary>How far back a finding looked.</summary>
    public static string HorizonOf(SignalFinding finding) => $"Over {StretchOf(finding.HorizonMonths)}";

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

    private static string WordFor(TrendDirection direction, DimensionMeasure measure) => (measure, direction) switch
    {
        (DimensionMeasure.Steadiness, TrendDirection.Rising) => "Swinging more",
        (DimensionMeasure.Steadiness, TrendDirection.Falling) => "Steadier",
        (DimensionMeasure.Steadiness, _) => "As steady",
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
