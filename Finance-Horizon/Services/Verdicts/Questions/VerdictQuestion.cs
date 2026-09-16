using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums;
using Finance_Horizon.Helpers.Verdicts;
using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// Every question answered the same way: its dimensions judged from their findings, read into a reading, and written up.
/// </summary>
/// <remarks>
/// A question only says what is particular to it: what it asks, the dimensions it needs, and the reading each combination
/// of their results comes to. Everything else is settled here once, so every question keeps the same rules about what
/// counts, what is not enough, and how an answer reads. See docs/design/question-catalogue.md.
/// </remarks>
public abstract class VerdictQuestion : IVerdictQuestion
{
    private readonly SignalFindings _findings;

    protected VerdictQuestion(SignalFindings findings)
    {
        _findings = findings;
    }

    public abstract QuestionDefinition Definition { get; }

    /// <summary>What the question needs to know, most important first, which is the order the answer gives them in.</summary>
    protected abstract IReadOnlyList<VerdictDimension> Dimensions { get; }

    /// <summary>
    /// The reading a combination of results comes to, or null where none fits, which is answered as no clear answer.
    /// </summary>
    /// <remarks>
    /// Only asked where every lead dimension the user has reached a direction. A dimension that changed recently is read
    /// by its longer direction, since the answer adds what changed recently on its own.
    /// </remarks>
    protected abstract VerdictReading? Read(DimensionResults results);

    #region Reading helpers

    /// <summary>
    /// What one signal concluded about a dimension, where it did so clearly enough to rely on: over the horizon asked for,
    /// or its longest. Null where it reached no such conclusion.
    /// </summary>
    /// <remarks>
    /// For a reading that turns on one signal rather than on the dimension's vote, such as whether most months rose. Looks
    /// through the findings that voted and the caveats alike. A finding close to its line is no basis for naming a
    /// reading, so it is passed over.
    /// </remarks>
    protected static SignalConclusion? ClearConclusion(DimensionResult result, string signalId,
        int? horizonMonths = null)
        => FindingsOf(result, signalId, horizonMonths)
            .FirstOrDefault(f => f.Confidence.Score >= VerdictAnalysis.MinimumConfidence)?.Conclusion;

    /// <summary>
    /// Which way a signal clearly pointed for a dimension: at the first of the horizons given where it did, or at its
    /// longest where none are given. Null where it pointed no way clearly.
    /// </summary>
    protected static TrendDirection? ClearDirection(DimensionResult result, string signalId, params int[] horizonsMonths)
    {
        if (horizonsMonths.Length == 0)
            return ClearConclusion(result, signalId) is { } longest ? VerdictAnalysis.DirectionOf(longest) : null;

        foreach (var horizon in horizonsMonths)
            if (ClearConclusion(result, signalId, horizon) is { } conclusion)
                return VerdictAnalysis.DirectionOf(conclusion);

        return null;
    }

    /// <summary>
    /// A signal's finding about a dimension that counted, however clearly: over the horizon asked for, or its longest. Null
    /// where none counted there.
    /// </summary>
    /// <remarks>
    /// For a figure rather than a conclusion, such as how far a finding says a figure moved or the months that stood out.
    /// Every finding that counted rests on enough data, whatever its clarity.
    /// </remarks>
    protected static SignalFinding? CountedFinding(DimensionResult result, string signalId, int? horizonMonths = null)
        => FindingsOf(result, signalId, horizonMonths).FirstOrDefault();

    /// <summary>The direction a dimension came to, or null where it came to none.</summary>
    protected static TrendDirection? DirectionOf(DimensionResult result)
        => VerdictAnalysis.DirectionOf(result.Outcome);

    /// <summary>Whether a direction is an improvement for a dimension: moving, and the way that is good news.</summary>
    protected static bool IsImprovement(DimensionResult result, TrendDirection? direction)
        => direction is { } moving && moving != TrendDirection.Flat && result.Dimension.GoodNews.Contains(moving);

    /// <summary>Whether a direction is a worsening for a dimension: moving, and not the way that is good news.</summary>
    protected static bool IsWorsening(DimensionResult result, TrendDirection? direction)
        => direction is { } moving && moving != TrendDirection.Flat && !result.Dimension.GoodNews.Contains(moving);

    /// <summary>
    /// The months that stood out for a dimension within its last few months, newest first. Empty where unusual months were
    /// not read alongside it, or none stood out.
    /// </summary>
    protected static IReadOnlyList<FlaggedMonth> StoodOutWithin(DimensionResult result, int months)
        => CountedFinding(result, SignalIdDictionary.UnusualMonths) is { } unusual
            ? unusual.FlaggedMonths
                .Where(f => f.Month > unusual.AsAt.AddMonths(-months))
                .OrderByDescending(f => f.Month)
                .ToList()
                .AsReadOnly()
            : [];

    /// <summary>The results for the dimensions the user has, in the order the question declares them.</summary>
    protected static IReadOnlyList<DimensionResult> Present(DimensionResults results)
        => results.All.Where(r => r.Outcome != DimensionOutcome.Absent).ToList().AsReadOnly();

    // A signal's findings about a dimension, from those that voted and those read alongside, longest horizon first
    private static IEnumerable<SignalFinding> FindingsOf(DimensionResult result, string signalId, int? horizonMonths)
        => result.Used
            .Concat(result.Caveats)
            .Where(f => f.Signal.Id == signalId && (horizonMonths is null || f.HorizonMonths == horizonMonths))
            .OrderByDescending(f => f.HorizonMonths);

    #endregion

    public async Task<VerdictAnswer> Answer()
    {
        var results = new List<DimensionResult>();

        foreach (var dimension in Dimensions)
            results.Add(VerdictAnalysis.Judge(dimension,
                await FindingsFor(dimension.Votes, dimension.Subject),
                await FindingsFor(dimension.Caveats, dimension.Subject)));

        var present = results.Where(r => r.Outcome != DimensionOutcome.Absent).ToList();
        var leads = present.Where(r => r.Dimension.Role == DimensionRole.Lead).ToList();
        // One sentence per dimension, and only that. What the years behind it say, and which months stood out, are
        // context rather than the answer: repeated across every card they were bulk that made one question look like
        // the next, so they moved into the detailed report.
        var sentences = present.Select(VerdictWording.DimensionSentence).OfType<string>().ToList();

        VerdictOutcome outcome;
        VerdictReading? reading = null;
        var summary = new List<string>();

        if (results.FirstOrDefault(r => r.Dimension.IsRequired && r.Outcome == DimensionOutcome.Absent) is { } missing)
        {
            outcome = VerdictOutcome.NotApplicable;
            summary.Add(VerdictWording.NotApplicable(missing.Dimension.Subject));
        }
        else if (leads.Count == 0)
        {
            outcome = VerdictOutcome.NotApplicable;
            summary.Add(VerdictWording.NothingToJudge);
        }
        else if (leads.Any(r => r.HasDirection))
        {
            // Asked even where a lead did not resolve. A question reads its readings from the findings rather than from
            // the dimension results, and most are written as "any type that...", so one subject nobody could settle
            // used to silence a question the rest of them answered perfectly well. Where a reading is named without
            // every lead the answer still says it is only partly answered, and the unresolved subject says so itself in
            // its own sentence.
            var everyLead = leads.All(r => r.HasDirection);
            reading = Read(new DimensionResults(results.AsReadOnly()));

            outcome = (reading, everyLead) switch
            {
                (not null, true) => VerdictOutcome.Answered,
                (not null, false) => VerdictOutcome.PartlyAnswered,
                (null, true) => VerdictOutcome.Mixed,
                _ => VerdictOutcome.PartlyAnswered
            };

            summary.Add(reading?.Opening
                        ?? (everyLead ? VerdictWording.NoClearAnswer : VerdictWording.PartlyAnswered));
            summary.AddRange(sentences);
        }
        else
        {
            // Each dimension's own sentence already says there is not enough, and why, so nothing opens it
            outcome = leads.Any(r => r.Outcome == DimensionOutcome.Mixed)
                ? VerdictOutcome.Mixed
                : VerdictOutcome.NotEnoughToSay;

            if (outcome == VerdictOutcome.Mixed)
                summary.Add(VerdictWording.NoClearAnswer);

            summary.AddRange(sentences);
        }

        return new VerdictAnswer(Definition, outcome, reading, summary.AsReadOnly(),
            present.Select(SectionFor).ToList().AsReadOnly(), AsAtOf(results));
    }

    private async Task<IReadOnlyList<SignalFinding>> FindingsFor(IEnumerable<string> signalIds, SignalSubject subject)
    {
        var findings = new List<SignalFinding>();
        foreach (var signalId in signalIds)
            findings.AddRange(await _findings.For(signalId, subject));

        return findings.AsReadOnly();
    }

    private static VerdictSection SectionFor(DimensionResult result)
    {
        var all = result.Used
            .Concat(result.SetAside.Select(s => s.Finding))
            .Concat(result.Caveats);

        // Only what holds for the subject as a whole. An account missing from one finding's months is said beside that
        // finding instead.
        var leftOut = all
            .SelectMany(f => f.Evidence.LeftOut)
            .Where(e => e.Reason is SignalExclusionReason.Closed or SignalExclusionReason.NothingRecorded)
            .DistinctBy(e => (e.Name, e.Reason))
            .Select(VerdictWording.LeftOutLine)
            .ToList()
            .AsReadOnly();

        var voted = new HashSet<SignalFinding>(result.Voted, ReferenceEqualityComparer.Instance);

        // Read alongside: the caveats, and any finding eligible to vote whose signal carried its weight at another
        // horizon. Listing those as what counted said a conclusion rested on measurements that were never weighed.
        var alongside = result.Used.Where(f => !voted.Contains(f)).Concat(result.Caveats);

        // A measure more than one signal shares belongs to the subject, so it is said once above them all. One that only
        // a single signal uses stays on that signal's own findings: two swing figures standing side by side under a
        // subject, with nothing saying which was which, read as a contradiction rather than as two ways of looking at it.
        var shared = result.Used
            .Concat(result.Caveats)
            .Where(f => f.Context is not null)
            .GroupBy(f => f.Context!)
            .Where(g => g.DistinctBy(f => f.Signal.Id).Count() > 1)
            .Select(g => g.Key)
            .ToHashSet();

        // What the years behind the settled run say, and which months stood out, come first: context for the subject
        // rather than part of the answer, which is where they moved to when every card was printing them.
        var context = new[] { VerdictWording.LongRunSentence(result), VerdictWording.StoodOutLine(result) }
            .OfType<string>()
            .Concat(result.Used
                .Concat(result.Caveats)
                .Select(f => f.Context)
                .OfType<string>()
                .Where(shared.Contains)
                .Distinct())
            .ToList()
            .AsReadOnly();

        return new VerdictSection(result.Dimension.Name, VerdictWording.ResultOf(result), VerdictWording.ToneOf(result),
            // What actually counted most first, which a finding close to its line did not
            result.Voted
                .OrderByDescending(f => f.WeightedConfidence)
                .ThenByDescending(f => f.HorizonMonths)
                .Select(f => EvidenceOf(f, LinesForUsed(f, shared)))
                .ToList()
                .AsReadOnly(),
            Ordered(alongside).Select(f => EvidenceOf(f, LinesFor(f, shared))).ToList().AsReadOnly(),
            result.SetAside
                .OrderByDescending(s => s.Finding.Signal.Weight)
                .ThenByDescending(s => s.Finding.HorizonMonths)
                .Select(s => EvidenceOf(s.Finding, [VerdictWording.SetAsideLine(s)]))
                .ToList()
                .AsReadOnly(),
            leftOut,
            context);
    }

    // The weightiest signal first, then the longest horizon
    private static IEnumerable<SignalFinding> Ordered(IEnumerable<SignalFinding> findings)
        => findings
            .OrderByDescending(f => f.Signal.Weight)
            .ThenByDescending(f => f.HorizonMonths);

    // What a finding that counted measured, and whether it sat so close to its line that it counted for little
    private static IEnumerable<string> LinesForUsed(SignalFinding finding, IReadOnlySet<string> shared)
    {
        var lines = LinesFor(finding, shared);

        return finding.Confidence.Clarity < VerdictAnalysis.MinimumConfidence
            ? lines.Append(VerdictWording.CloseToCall)
            : lines;
    }

    // What a finding measured, and what it was measured against where no other signal shares that
    private static IEnumerable<string> LinesFor(SignalFinding finding, IReadOnlySet<string> shared)
        => finding.Context is { } context && !shared.Contains(context)
            ? finding.Details.Append(context)
            : finding.Details;

    private static VerdictEvidence EvidenceOf(SignalFinding finding, IEnumerable<string> lines)
    {
        var missingHere = finding.Evidence.LeftOut
            .Where(e => e.Reason is not (SignalExclusionReason.Closed or SignalExclusionReason.NothingRecorded))
            .Select(VerdictWording.LeftOutLine);

        return new VerdictEvidence(finding.Signal.Title, VerdictWording.ConclusionOf(finding.Conclusion),
            VerdictWording.HorizonOf(finding), lines.Concat(missingHere).ToList().AsReadOnly(),
            PageFor(finding.Signal.ReportId));
    }

    private static string? PageFor(string? reportId)
        => reportId is null ? null : ReportPages.All.FirstOrDefault(p => p.ReportIds.Contains(reportId))?.Page;

    // The earliest anchor among the findings, which is the open window wherever an account was read. Taking the latest
    // put a card reading recurring payments, which run to today, a month ahead of the account figures beside it and a
    // month ahead of every other card on the page.
    private static DateTime AsAtOf(IEnumerable<DimensionResult> results)
    {
        var anchor = results
            .SelectMany(r => r.Used.Concat(r.SetAside.Select(s => s.Finding)).Concat(r.Caveats))
            .Select(f => f.AsAt)
            .DefaultIfEmpty(DateTime.Today)
            .Min();

        return new DateTime(anchor.Year, anchor.Month, 1);
    }
}
