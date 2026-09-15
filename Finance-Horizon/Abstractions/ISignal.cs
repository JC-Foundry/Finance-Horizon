using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Abstractions;

/// <summary>Measures one thing about the data, for any question to draw on.</summary>
/// <remarks>
/// Independent of every question. A signal reads cached report data through the same analysis helpers the reports use,
/// so it never disagrees with the report that shows what it measures. It is neutral, saying which way something moved
/// and never whether that is good news, since that depends on the subject and on what is being asked.
/// </remarks>
public interface ISignal
{
    /// <summary>The signal's entry in the catalogue.</summary>
    SignalDefinition Definition { get; }

    /// <summary>A finding for every subject the signal covers, at each of its horizons.</summary>
    Task<IReadOnlyList<SignalFinding>> Measure();
}
