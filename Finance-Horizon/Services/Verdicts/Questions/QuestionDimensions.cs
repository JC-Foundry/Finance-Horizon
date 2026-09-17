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
