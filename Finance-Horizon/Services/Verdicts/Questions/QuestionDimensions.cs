using Finance_Horizon.Enums;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts.Questions;

/// <summary>
/// The dimensions questions are built from, each subject's name and good news settled once.
/// </summary>
/// <remarks>
/// Good news is the same for a subject whatever the question: savings rising, current accounts holding or rising, what is
/// owed on cards and what recurring payments cost holding or falling, and anything swinging less. A question only says the
/// role, the signals, and, with <c>with { IsRequired = true }</c>, whether it needs the subject at all.
/// </remarks>
public static class QuestionDimensions
{
    public static VerdictDimension Savings(DimensionRole role, IReadOnlyList<string> votes,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Savings), SignalSubject.Savings, role, [TrendDirection.Rising], votes, caveats ?? []);

    public static VerdictDimension CurrentAccounts(DimensionRole role, IReadOnlyList<string> votes,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Debit), SignalSubject.Debit, role, [TrendDirection.Flat, TrendDirection.Rising], votes,
            caveats ?? []);

    public static VerdictDimension Cards(DimensionRole role, IReadOnlyList<string> votes,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.Credit), SignalSubject.Credit, role, [TrendDirection.Flat, TrendDirection.Falling],
            votes, caveats ?? []);

    public static VerdictDimension RecurringPayments(DimensionRole role, IReadOnlyList<string> votes,
        IReadOnlyList<string>? caveats = null)
        => new(NameOf(SignalSubject.RecurringPayments), SignalSubject.RecurringPayments, role,
            [TrendDirection.Flat, TrendDirection.Falling], votes, caveats ?? []);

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
