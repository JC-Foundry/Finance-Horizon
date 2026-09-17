using FH.Data.Enums;
using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Helpers.Reports;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;

namespace Finance_Horizon.Services.Verdicts.Signals;

/// <summary>
/// A signal read from where accounts stand, measured for each account type the user has open accounts of.
/// </summary>
/// <remarks>
/// Settles once what every such signal shares: which accounts count, what they could have given and did, how current the
/// figures are, and where the line between two conclusions sits.
/// <para>
/// Each type is read as its total, as the reports and the Dashboard's trend tiles read it, with an account counting from
/// its first recorded snapshot. Money moved into a newly tracked account therefore stays in the total rather than
/// reading as a fall. The cost, as in report 1, is that an account tracked with money already in it steps the total up
/// where it starts, and a month missing one account's snapshot dips. Closed accounts are always left out.
/// </para>
/// <para>
/// The usual swing, which is the line between about the same and a real change, leaves out the months that stood out, so
/// one exceptional month does not make a year of real movement read as ordinary. The reports keep the ordinary measure.
/// </para>
/// </remarks>
public abstract class PositionSignal : ISignal
{
    private const string TooLittleMovement = "Too few months have moved to tell a real change from the usual swing.";

    private readonly PositionsCache _positions;

    protected PositionSignal(PositionsCache positions)
    {
        _positions = positions;
    }

    public abstract SignalDefinition Definition { get; }

    public async Task<IReadOnlyList<SignalFinding>> Measure()
    {
        var data = await _positions.Get();
        var findings = new List<SignalFinding>();

        foreach (var type in Enum.GetValues<AccountType>())
        {
            var accounts = PositionAnalysis.OpenAccounts(data, type);
            if (accounts.Count == 0)
                continue;

            var closed = data.Accounts
                .Where(a => a.AccountType == type && a.IsClosed)
                .ToList()
                .AsReadOnly();

            // Once for the type, since every horizon reads the same total and the same months stood out
            var total = PositionAnalysis.Total(accounts).Totals;
            var stoodOut = MonthsThatStoodOut(total, data.OpenWindow);

            foreach (var horizon in Definition.Horizons)
                findings.Add(MeasureFor(new PositionSignalContext(type, accounts, closed, total, data.OpenWindow,
                    horizon, stoodOut)));
        }

        return findings.AsReadOnly();
    }

    /// <summary>The finding for one type at one horizon.</summary>
    protected abstract SignalFinding MeasureFor(PositionSignalContext context);

    /// <summary>
    /// The months whose movement stood out, over the two years up to the open window.
    /// </summary>
    /// <remarks>
    /// Read exactly as the unusual months signal reads them, so the months a verdict names are the months its usual
    /// swing leaves out. Two years, since steadiness sets the last year against the same months the year before and has
    /// to leave them out on both sides.
    /// </remarks>
    private static IReadOnlySet<DateTime> MonthsThatStoodOut(MonthlySeries total, DateTime openWindow)
    {
        var first = openWindow.AddMonths(1 - SeriesAnalysis.WobbleBaselineMonths).AddYears(-1);

        // Every month judged, and the year before each of them that it is judged against
        var spans = SeriesAnalysis.MonthlySpans(first.AddMonths(-SeriesAnalysis.WobbleBaselineMonths), openWindow);

        return SeriesAnalysis
            .FlagUnusual(SeriesAnalysis.Movements(total, spans), first, openWindow, SeriesAnalysis.UnusualDeviations)
            .Select(u => u.Movement.Span.To)
            .ToHashSet();
    }

    protected SignalFinding Finding(PositionSignalContext context, SignalConclusion conclusion,
        SignalEvidence evidence, SignalConfidence confidence)
        => new(Definition, context.Subject, context.HorizonMonths, context.OpenWindow, conclusion, evidence, confidence);

    /// <summary>A finding that cannot conclude anything, saying why.</summary>
    /// <param name="length">How much of the history the method needs was there, which is usually why.</param>
    protected SignalFinding NotEnough(PositionSignalContext context, SignalEvidence evidence, decimal length,
        string reason)
        => Finding(context, SignalConclusion.NotEnoughToSay, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context), 0))
            with
            {
                Details = [reason]
            };

    #region Shared measurements

    /// <summary>
    /// The last stretch of the horizon's months against an earlier stretch: the type's average total over each, with its
    /// usual monthly swing as the line for about the same.
    /// </summary>
    /// <remarks>
    /// Both stretches are named by their own months rather than described, since "the same months a year earlier" and
    /// "the 12 months before" are the same months at a twelve month horizon, and a reader cannot check a comparison
    /// whose windows are never stated.
    /// </remarks>
    protected SignalFinding MeasureComparison(PositionSignalContext context, DateTime earlierFirst,
        DateTime earlierLast)
    {
        var laterFirst = context.OpenWindow.AddMonths(1 - context.HorizonMonths);
        var laterLast = context.OpenWindow;

        var laterTotals = ValuesBetween(context.Total, laterFirst, laterLast);
        var earlierTotals = ValuesBetween(context.Total, earlierFirst, earlierLast);

        var evidence = EvidenceFor(context, (earlierFirst, earlierLast), (laterFirst, laterLast));

        // The line between about the same and a real change is the usual swing, which needs a year of movement behind it
        var baseline = UsualMovements(context);
        var length = Share(baseline.Count, SeriesAnalysis.WobbleBaselineMonths);

        if (laterTotals.Count == 0 || earlierTotals.Count == 0)
            return NotEnough(context, evidence, length, "Nothing was recorded in one of the two stretches of months.");

        if (SeriesAnalysis.WobbleWithout(baseline, context.StoodOut) is not { } wobble)
            return NotEnough(context, evidence, length, TooLittleMovement);

        var later = laterTotals.Average();
        var earlier = earlierTotals.Average();
        var change = later - earlier;

        var conclusion = Math.Abs(change) <= wobble ? SignalConclusion.AboutTheSame
            : change > 0 ? SignalConclusion.Higher
            : SignalConclusion.Lower;

        // An account first recorded part way through is in one side of the comparison and not the other. Measured by the
        // figures it contributes rather than by counting accounts, so a small account opened recently costs a comparison
        // far less than a card that has carried most of the total since it started.
        var startedLater = context.Accounts
            .Where(a => a.Snapshots.FirstMonth is { } first && first > earlierFirst && first <= laterLast)
            .ToList();

        // Only the months actually compared: the two stretches, not the gap a year-earlier comparison leaves between them
        var months = MonthsFrom(earlierFirst, earlierLast)
            .Concat(MonthsFrom(laterFirst, laterLast))
            .Distinct()
            .ToList();

        var figures = 0;
        var figuresStartedLater = 0;

        foreach (var account in context.Accounts)
        {
            var recorded = months.Count(month => account.Snapshots.TryGetValue(month, out _));
            figures += recorded;

            if (startedLater.Contains(account))
                figuresStartedLater += recorded;
        }

        var lines = new List<string>
        {
            $"Averaged {later:C} over {MonthRange(laterFirst, laterLast)}, against {earlier:C} over {MonthRange(earlierFirst, earlierLast)}"
        };

        if (startedLater.Count > 0)
            lines.Add(StartedLaterLine(startedLater));

        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context),
                    ClarityAgainstLine(change, wobble))
                {
                    Comparability = figures == 0 ? 0 : Share(figures - figuresStartedLater, figures)
                })
            with
            {
                Change = new SignalChange(change, SignalChangeUnit.BetweenAverages),
                Details = lines.AsReadOnly(),
                Context = UsualSwingLine(wobble)
            };
    }

    /// <summary>That an account was not being tracked across both stretches, so the two do not count the same accounts.</summary>
    private static string StartedLaterLine(IReadOnlyList<PositionAccount> accounts)
    {
        var named = string.Join(" and ",
            accounts.Select(a => $"{a.Name} was only tracked from {a.Snapshots.FirstMonth!.Value:MMM yyyy}"));

        return $"{named}, so the earlier months do not include {(accounts.Count == 1 ? "it" : "them")}";
    }

    /// <summary>
    /// Which way a series of the type is heading over the horizon: its average monthly movement against how much it
    /// usually swings across the year, judged as the Dashboard's trend tiles judge direction.
    /// </summary>
    /// <param name="series">What to judge: the type's total, or its rolling average.</param>
    /// <param name="swingOpening">How the usual swing line opens, where the series is not the plain total.</param>
    protected SignalFinding MeasureDirection(PositionSignalContext context, MonthlySeries series,
        string swingOpening = "Usually swings")
    {
        var openWindow = context.OpenWindow;

        // A year of movements, which the usual swing is measured over and which holds every horizon judged
        var spans = SeriesAnalysis.MonthlySpans(openWindow.AddMonths(1 - SeriesAnalysis.WobbleBaselineMonths),
            openWindow);
        var movements = SeriesAnalysis.Movements(series, spans);

        var evidence = EvidenceFor(context, (openWindow.AddMonths(-context.HorizonMonths), openWindow));

        decimal? WobbleOf(IReadOnlyCollection<Movement> measured)
            => SeriesAnalysis.WobbleWithout(measured, context.StoodOut);

        var judgement = SeriesAnalysis.JudgeDirection(movements, openWindow, context.HorizonMonths, WobbleOf);

        // The same year of movements the judgement measured its wobble over, measured the same way, so the two agree
        if (judgement is null || WobbleOf(movements) is not { } wobble)
            return NotEnough(context, evidence, Share(movements.Count, SeriesAnalysis.WobbleBaselineMonths),
                TooLittleMovement);

        var length = Math.Min(Share(judgement.MonthsJudged, context.HorizonMonths),
            Share(movements.Count, SeriesAnalysis.WobbleBaselineMonths));

        var average = judgement.Change / judgement.MonthsJudged;
        var conclusion = judgement.Direction switch
        {
            TrendDirection.Rising => SignalConclusion.Rising,
            TrendDirection.Falling => SignalConclusion.Falling,
            _ => SignalConclusion.Flat
        };

        // Against the same line the judgement used, so how clear a finding is cannot disagree with what it concluded
        return Finding(context, conclusion, evidence,
                new SignalConfidence(evidence.Coverage, length, Freshness(evidence, context),
                    ClarityAgainstLine(judgement.Change,
                        SeriesAnalysis.DirectionLine(wobble, judgement.MonthsJudged))))
            with
            {
                Change = new SignalChange(average, SignalChangeUnit.PerMonth),
                Details = [MovementLine(average, judgement.MonthsJudged)],
                Context = UsualSwingLine(wobble, swingOpening)
            };
    }

    /// <summary>
    /// The type's total's movements over the year up to the open window, which how much it usually swings is measured
    /// from.
    /// </summary>
    protected static IReadOnlyList<Movement> UsualMovements(PositionSignalContext context)
        => SeriesAnalysis.Movements(context.Total,
            SeriesAnalysis.MonthlySpans(context.OpenWindow.AddMonths(1 - SeriesAnalysis.WobbleBaselineMonths),
                context.OpenWindow));

    #endregion

    #region Evidence and confidence

    /// <summary>
    /// What the signal could have had across its windows, and what it used: every figure recorded in them counts towards
    /// the total.
    /// </summary>
    /// <param name="windows">The months looked across, each from its first month to its last, both included.</param>
    protected static SignalEvidence EvidenceFor(PositionSignalContext context,
        params (DateTime First, DateTime Last)[] windows)
    {
        var months = windows
            .SelectMany(w => MonthsFrom(w.First, w.Last))
            .Distinct()
            .Order()
            .ToList();

        var last = windows.Max(w => w.Last);

        var possible = 0;
        var figures = 0;
        var recordedMonths = new HashSet<DateTime>();
        DateTime? latest = null;

        var counted = new List<string>();
        var leftOut = new List<SignalExclusion>();

        foreach (var account in context.Accounts)
        {
            if (account.Snapshots.FirstMonth is { } first)
                possible += months.Count(month => month >= first);

            var recorded = months.Where(month => account.Snapshots.TryGetValue(month, out _)).ToList();

            if (recorded.Count == 0)
            {
                leftOut.Add(new SignalExclusion(account.Name, ReasonLeftOut(account, last)));
                continue;
            }

            counted.Add(account.Name);
            figures += recorded.Count;
            recordedMonths.UnionWith(recorded);

            if (latest is null || recorded[^1] > latest)
                latest = recorded[^1];
        }

        leftOut.AddRange(context.Closed.Select(a => new SignalExclusion(a.Name, SignalExclusionReason.Closed)));

        return new SignalEvidence(months.Count, recordedMonths.Count, possible, figures, counted.AsReadOnly(),
            leftOut.AsReadOnly(), latest);
    }

    /// <summary>
    /// How current the figures are: fully where the latest reaches the month before the open window, and not at all a
    /// whole horizon behind it.
    /// </summary>
    /// <remarks>
    /// Measured from the month before the open window, since the open window itself not being recorded yet is normal at
    /// the start of every window and says nothing about the figures being out of date.
    /// </remarks>
    protected static decimal Freshness(SignalEvidence evidence, PositionSignalContext context)
    {
        if (evidence.LatestMonth is not { } latest)
            return 0;

        var behind = Math.Max(0, MonthsBetween(latest, context.OpenWindow.AddMonths(-1)));
        return Share(context.HorizonMonths - behind, context.HorizonMonths);
    }

    /// <summary>
    /// How clearly an amount sits on one side of the line between two conclusions: nothing on the line itself, and fully
    /// once it is as far again past the line, or all the way down to nothing.
    /// </summary>
    protected static decimal ClarityAgainstLine(decimal amount, decimal line)
    {
        var distance = line == 0 ? (amount == 0 ? 0 : 2) : Math.Abs(amount) / line;
        return Math.Min(1, Math.Abs(distance - 1));
    }

    /// <summary>A part of a whole, held between nothing and one.</summary>
    protected static decimal Share(decimal part, decimal whole)
        => whole <= 0 ? 0 : Math.Clamp(part / whole, 0, 1);

    private static SignalExclusionReason ReasonLeftOut(PositionAccount account, DateTime last)
        => account.Snapshots.FirstMonth switch
        {
            null => SignalExclusionReason.NothingRecorded,
            { } first when first > last => SignalExclusionReason.StartedLater,
            _ => SignalExclusionReason.NotRecordedInWindow
        };

    #endregion

    #region Months and lines

    /// <summary>Every month from the first to the last, both included.</summary>
    protected static IEnumerable<DateTime> MonthsFrom(DateTime first, DateTime last)
    {
        for (var month = new DateTime(first.Year, first.Month, 1); month <= last; month = month.AddMonths(1))
            yield return month;
    }

    protected static int MonthsBetween(DateTime first, DateTime last)
        => (last.Year - first.Year) * 12 + last.Month - first.Month;

    /// <summary>A series' figures from the first month to the last, both included.</summary>
    protected static List<decimal> ValuesBetween(MonthlySeries series, DateTime first, DateTime last)
        => series.Values
            .Where(v => v.Key >= first && v.Key <= last)
            .Select(v => v.Value)
            .ToList();

    /// <summary>A stretch of months as a reader would name it, such as "Sep 2025 to Aug 2026".</summary>
    protected static string MonthRange(DateTime first, DateTime last)
        => first == last ? first.ToString("MMM yyyy") : $"{first:MMM yyyy} to {last:MMM yyyy}";

    protected static string MovementLine(decimal average, int months) => average == 0
        ? $"Did not move on average over {months} months"
        : $"Moved {ReportTooltips.Signed(average)} a month on average over {months} months";

    /// <param name="opening">
    /// How the line opens, where the figure is not the subject's plain month to month swing. A signal reading a series
    /// of its own has to say so: two swing figures for one subject with nothing to tell them apart read as a
    /// contradiction rather than as two ways of looking at it.
    /// </param>
    protected static string UsualSwingLine(decimal wobble, string opening = "Usually swings")
        => $"{opening} by about {wobble:C} a month, leaving aside months that stood out";

    #endregion
}
