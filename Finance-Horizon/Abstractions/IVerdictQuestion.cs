using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Abstractions;

/// <summary>Answers one question about someone's money from the signal catalogue.</summary>
/// <remarks>
/// Every question is answered the same way, from findings rather than the database, so a page can answer several of them
/// and measure each signal only once.
/// </remarks>
public interface IVerdictQuestion
{
    /// <summary>The question's entry in the catalogue.</summary>
    QuestionDefinition Definition { get; }

    /// <summary>The short answer, and the detailed report behind it.</summary>
    Task<VerdictAnswer> Answer();
}
