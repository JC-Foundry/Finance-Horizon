using FH.Data.Enums;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Models.Verdicts;

/// <summary>
/// One entry in the signal catalogue: what a signal measures, the kind of conclusion it reaches, and how much that counts.
/// </summary>
/// <param name="Id">A fixed slug from <see cref="SignalIdDictionary"/>.</param>
/// <param name="Measures">What the signal measures, in a sentence.</param>
/// <param name="Horizons">How many months back each finding looks. A finding is made for each.</param>
public sealed record SignalDefinition(
    string Id,
    string Title,
    string Measures,
    SignalKind Kind,
    SignalWeight Weight,
    IReadOnlyList<int> Horizons)
{
    /// <summary>
    /// The report where what the signal measures can be seen, from <see cref="ReportIdDictionary"/>, or null where none
    /// shows it.
    /// </summary>
    public string? ReportId { get; init; }

    /// <summary>
    /// Whether the signal sets the recent months against the same months a year earlier, at every horizon it reads.
    /// </summary>
    /// <remarks>
    /// Such a comparison reaches back a year however short its horizon, so where a mixed result leans on the recent
    /// months it counts for less. It is what takes the season out, so it is weakened there rather than left out.
    /// </remarks>
    public bool IsYearOnYear { get; init; }
}

/// <summary>
/// What a signal found about one subject over one horizon: its conclusion, what it rests on, and how far it can be trusted.
/// </summary>
/// <param name="AsAt">What the finding is anchored on: the open window's month for positions, today for prices.</param>
public sealed record SignalFinding(
    SignalDefinition Signal,
    SignalSubject Subject,
    int HorizonMonths,
    DateTime AsAt,
    SignalConclusion Conclusion,
    SignalEvidence Evidence,
    SignalConfidence Confidence)
{
    /// <summary>One of the conclusions the signal's kind can reach, or not enough to say.</summary>
    public SignalConclusion Conclusion { get; init; } = Conclusion.BelongsTo(Signal.Kind)
        ? Conclusion
        : throw new ArgumentException($"A {Signal.Kind} signal cannot conclude {Conclusion}.", nameof(Conclusion));

    /// <summary>The figure the conclusion rests on, or null where there is none, such as not enough to say.</summary>
    public SignalChange? Change { get; init; }

    /// <summary>What was measured, line by line, already written.</summary>
    public IReadOnlyList<string> Details { get; init; } = [];

    /// <summary>
    /// What the finding was measured against, such as how much the figure usually swings. Null where there is none.
    /// </summary>
    /// <remarks>
    /// Kept apart from <see cref="Details"/> because several findings about one subject share it. Repeated under every
    /// row it made each of them look like another separate reason for the same conclusion, so the detailed report shows
    /// each distinct one once for the subject instead.
    /// </remarks>
    public string? Context { get; init; }

    /// <summary>The months that stood out over the horizon, for a signal about unusual months.</summary>
    public IReadOnlyList<FlaggedMonth> FlaggedMonths { get; init; } = [];

    /// <summary>
    /// The months that stood out over the same stretch a year earlier, for a signal about unusual months, so a question can
    /// tell whether they are becoming more or less frequent. Null where that stretch could not be judged.
    /// </summary>
    public IReadOnlyList<FlaggedMonth>? EarlierFlaggedMonths { get; init; }

    public bool IsConclusive => Conclusion != SignalConclusion.NotEnoughToSay;

    /// <summary>How much the finding counts for: the signal's fixed weight, scaled by the finding's confidence.</summary>
    public decimal WeightedConfidence => (int)Signal.Weight * Confidence.Score;
}

/// <summary>A signed figure, and what it measures across.</summary>
public sealed record SignalChange(decimal Amount, SignalChangeUnit Unit);

/// <summary>A month that stood out, and how far the figure moved in it.</summary>
public sealed record FlaggedMonth(DateTime Month, decimal Change);

/// <summary>What a signal could have had, and what it used.</summary>
/// <param name="MonthsInWindow">How many months the signal looks across.</param>
/// <param name="MonthsRecorded">How many of them hold a figure it used.</param>
/// <param name="FiguresPossible">
/// The figures it could have had: each account for each month looked across, counted from its first recorded snapshot,
/// since the months before it were never missing.
/// </param>
/// <param name="FiguresUsed">The figures that were recorded and went into it.</param>
/// <param name="Counted">What was counted, by name.</param>
/// <param name="LeftOut">What was left out, and why.</param>
/// <param name="LatestMonth">The latest month holding a figure it used, or null where it used none.</param>
public sealed record SignalEvidence(
    int MonthsInWindow,
    int MonthsRecorded,
    int FiguresPossible,
    int FiguresUsed,
    IReadOnlyList<string> Counted,
    IReadOnlyList<SignalExclusion> LeftOut,
    DateTime? LatestMonth)
{
    /// <summary>The share of the possible figures that were used, from nothing to one.</summary>
    public decimal Coverage => FiguresPossible == 0 ? 0 : (decimal)FiguresUsed / FiguresPossible;
}

/// <summary>Something left out of a finding, and why.</summary>
public sealed record SignalExclusion(string Name, SignalExclusionReason Reason);

/// <summary>How far a finding can be trusted, from four parts each between nothing and one.</summary>
/// <param name="Coverage">How much of what the signal could have had was recorded.</param>
/// <param name="Length">Whether there was enough history for the method, such as enough months of movement.</param>
/// <param name="Freshness">How current the figures are.</param>
/// <param name="Clarity">How far past the line between two conclusions the finding sits: nothing on the line itself.</param>
/// <remarks>
/// Only as confident as the weakest part rather than their average, so a full record of two months cannot pass for a year
/// of history.
/// </remarks>
public sealed record SignalConfidence(decimal Coverage, decimal Length, decimal Freshness, decimal Clarity)
{
    /// <summary>
    /// Whether the same accounts were being tracked across everything the finding compares, from nothing to one. One
    /// where they all were, which is the only case for a finding that compares nothing.
    /// </summary>
    /// <remarks>
    /// A comparison spanning the month an account was first recorded sets a total holding that account against one that
    /// never could have. A total adds up what was recorded, so the step is real and stays, but the comparison across it
    /// is worth less than one between the same accounts throughout.
    /// </remarks>
    public decimal Comparability { get; init; } = 1;

    public decimal Score => Math.Min(DataScore, Clarity);

    /// <summary>
    /// How far the data behind the finding can be trusted, leaving aside how close to a line it sits: the weakest of
    /// coverage, length, freshness and comparability.
    /// </summary>
    /// <remarks>
    /// Kept apart from clarity, so a finding that sits near a line on plenty of data reads as close to call rather than as
    /// too little to go on.
    /// </remarks>
    public decimal DataScore => Math.Min(Math.Min(Coverage, Comparability), Math.Min(Length, Freshness));

    /// <summary>The part the score comes from, the first listed where two are equally weak.</summary>
    public ConfidenceComponent Weakest => Score == Coverage ? ConfidenceComponent.Coverage
        : Score == Length ? ConfidenceComponent.Length
        : Score == Freshness ? ConfidenceComponent.Freshness
        : Score == Comparability ? ConfidenceComponent.Comparability
        : ConfidenceComponent.Clarity;

    /// <summary>The part the data score comes from, the first listed where two are equally weak.</summary>
    public ConfidenceComponent WeakestData => DataScore == Coverage ? ConfidenceComponent.Coverage
        : DataScore == Length ? ConfidenceComponent.Length
        : DataScore == Freshness ? ConfidenceComponent.Freshness
        : ConfidenceComponent.Comparability;
}

/// <summary>One account type at one horizon, as a signal read from where accounts stand measures it.</summary>
/// <param name="Accounts">The type's open accounts.</param>
/// <param name="Closed">The type's closed accounts, which are always left out.</param>
/// <param name="Total">
/// The type's total for each month, as the reports read it: whatever was recorded added up, with an account counting from
/// its first recorded snapshot.
/// </param>
/// <param name="OpenWindow">The month the application is asking for, which the finding is anchored on.</param>
/// <param name="StoodOut">
/// The months of the type's total that stood out, exactly as the unusual months signal names them. Every signal leaves
/// these out of its usual swing, so what a card says stood out is what its swing left out.
/// </param>
public sealed record PositionSignalContext(
    AccountType Type,
    IReadOnlyList<PositionAccount> Accounts,
    IReadOnlyList<PositionAccount> Closed,
    MonthlySeries Total,
    DateTime OpenWindow,
    int HorizonMonths,
    IReadOnlySet<DateTime> StoodOut)
{
    public SignalSubject Subject => Type switch
    {
        AccountType.Debit => SignalSubject.Debit,
        AccountType.Savings => SignalSubject.Savings,
        AccountType.Credit => SignalSubject.Credit,
        _ => throw new InvalidOperationException($"Account type {Type} is not a signal subject.")
    };
}
