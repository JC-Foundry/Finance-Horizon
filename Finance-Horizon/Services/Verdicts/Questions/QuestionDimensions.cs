using FH.Data.Enums;
using Finance_Horizon.Enums.Reports;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Enums.Verdicts;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// The dimensions questions are built from, each subject's name, good news and votes settled once.
/// </summary>
/// <remarks>
/// Good news is the same for a subject whatever the question: savings rising, current accounts holding or rising, what is
/// owed on cards and what recurring payments cost holding or falling, and anything swinging less. A question only says the
/// role, what it reads alongside, and, with <c>with { IsRequired = true }</c>, whether it needs the subject at all.
/// <para>
/// <b>The votes are not a question's to choose.</b> Every question judging which way a subject is heading votes the same
/// signals, so a subject comes to one direction however many cards state it, and the trend tiles show that same direction.
/// When each question chose its own, savings read as falling on one card, steady on another and without a clear direction
/// on a third, all from the same figures. Questions differ in what they ask, through their readings and framings, never in
/// what the data is doing.
/// </para>
/// </remarks>
public static class QuestionDimensions
{
    /// <summary>
    /// The signals that decide which way an account type is heading, for every question and the trend tiles alike.
    /// </summary>
    /// <remarks>
    /// Every direction and comparison signal but the projection, which is a forecast of the same months rather than a
    /// reading of them. Questions setting where things are projected to go against where they have been read it alongside,
    /// which would compare it partly with itself if it voted.
    /// </remarks>
    public static IReadOnlyList<string> AccountVotes { get; } =
    [
        SignalIdDictionary.PeriodComparison,
        SignalIdDictionary.SameMonthsLastYear,
        SignalIdDictionary.Direction,
        SignalIdDictionary.SmoothedDirection,
        SignalIdDictionary.MonthlyMovement
    ];

    /// <summary>The signals that decide which way what recurring payments cost is heading.</summary>
    public static IReadOnlyList<string> CommitmentVotes { get; } = [SignalIdDictionary.CommitmentCost];

    /// <summary>The signal that decides whether a subject has crept one way across the years.</summary>
    public static IReadOnlyList<string> DriftVotes { get; } = [SignalIdDictionary.LongTermDrift];

    /// <summary>The signal that decides whether a subject held one level or moved to another.</summary>
    public static IReadOnlyList<string> SettledVotes { get; } = [SignalIdDictionary.SharpChange];

    /// <summary>The signal that decides how often a subject sat below zero.</summary>
    public static IReadOnlyList<string> LevelVotes { get; } = [SignalIdDictionary.Overdrawn];

    public static VerdictDimension Savings(DimensionRole role, IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Savings), SignalSubject.Savings, role, [TrendDirection.Rising], AccountVotes,
            caveats ?? []);

    public static VerdictDimension CurrentAccounts(DimensionRole role, IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Debit), SignalSubject.Debit, role, [TrendDirection.Flat, TrendDirection.Rising],
            AccountVotes, caveats ?? []);

    public static VerdictDimension Cards(DimensionRole role, IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Credit), SignalSubject.Credit, role, [TrendDirection.Flat, TrendDirection.Falling],
            AccountVotes, caveats ?? []);

    public static VerdictDimension RecurringPayments(DimensionRole role, IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.RecurringPayments), SignalSubject.RecurringPayments, role,
            [TrendDirection.Flat, TrendDirection.Falling], CommitmentVotes, caveats ?? []);

    /// <summary>The dimension for an account type, for anything that judges each type the user has in turn.</summary>
    public static VerdictDimension ForType(AccountType type, DimensionRole role, IReadOnlyList<string>? caveats = null)
        => type switch
        {
            AccountType.Savings => Savings(role, caveats),
            AccountType.Debit => CurrentAccounts(role, caveats),
            AccountType.Credit => Cards(role, caveats),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not an account type a question can judge.")
        };

    /// <summary>
    /// A subject judged on whether it has crept one way across the years rather than on where it is heading now.
    /// </summary>
    /// <remarks>
    /// Good news is the same as it is for a direction, since a creep upward in savings is welcome for exactly the
    /// reasons a rise is. Only the stretch and the method differ.
    /// </remarks>
    public static VerdictDimension Drift(SignalSubject subject, DimensionRole role,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(subject), subject, role, GoodNewsFor(subject), DriftVotes, caveats ?? [])
        {
            Measure = DimensionMeasure.Drift
        };

    /// <summary>A subject judged on whether it held one level or moved to another.</summary>
    /// <remarks>
    /// A level that moved is judged the way any movement is: fifteen hundred pounds more in savings is good news
    /// whatever shape the move took, and the same on a card is not. Holding one level is neither, and says so by being
    /// in neither list: the money did not go anywhere, so there is nothing to welcome or regret.
    /// </remarks>
    public static VerdictDimension Settled(SignalSubject subject, DimensionRole role,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(subject), subject, role, MovementGoodNewsFor(subject), SettledVotes, caveats ?? [])
        {
            Measure = DimensionMeasure.Settledness
        };

    /// <summary>Current accounts judged on how often they sat below zero.</summary>
    /// <remarks>
    /// Current accounts only, since savings and what is owed on a card cannot be below zero. Never below zero reads as
    /// falling, which is the good news.
    /// </remarks>
    public static VerdictDimension BelowZero(DimensionRole role, IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Debit), SignalSubject.Debit, role, [TrendDirection.Falling], LevelVotes,
            caveats ?? [])
        {
            Measure = DimensionMeasure.Level
        };

    /// <summary>
    /// Which way is good news for a subject where it has actually moved, holding still being neither.
    /// </summary>
    /// <remarks>
    /// The same directions as <see cref="GoodNewsFor"/> without flat, for a measure where holding still is not an
    /// outcome to be welcomed but the absence of one.
    /// </remarks>
    private static IReadOnlyList<TrendDirection> MovementGoodNewsFor(SignalSubject subject) => subject switch
    {
        SignalSubject.Credit or SignalSubject.RecurringPayments => [TrendDirection.Falling],
        SignalSubject.Savings or SignalSubject.Debit => [TrendDirection.Rising],
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, "Not a subject a question can judge.")
    };

    /// <summary>What counts as good news for a subject, wherever it is judged on which way it has gone.</summary>
    private static IReadOnlyList<TrendDirection> GoodNewsFor(SignalSubject subject) => subject switch
    {
        SignalSubject.Savings => [TrendDirection.Rising],
        SignalSubject.Debit => [TrendDirection.Flat, TrendDirection.Rising],
        SignalSubject.Credit => [TrendDirection.Flat, TrendDirection.Falling],
        SignalSubject.RecurringPayments => [TrendDirection.Flat, TrendDirection.Falling],
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, "Not a subject a question can judge.")
    };

    /// <summary>A subject judged on how much it swings rather than which way it is heading.</summary>
    public static VerdictDimension Steadiness(SignalSubject subject, DimensionRole role,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(subject), subject, role, [TrendDirection.Flat, TrendDirection.Falling],
            [SignalIdDictionary.Steadiness], caveats ?? [])
        {
            Measure = DimensionMeasure.Steadiness
        };

    private static string NameOf(SignalSubject subject) => subject switch
    {
        SignalSubject.Savings => "Savings",
        SignalSubject.Debit => "Current accounts",
        SignalSubject.Credit => "Cards",
        SignalSubject.RecurringPayments => "Recurring payments",
        _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, "Not a subject a question can judge.")
    };
}
