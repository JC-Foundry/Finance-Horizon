using Finance_Horizon.Abstractions;
using Finance_Horizon.Enums.Signals;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts;

/// <summary>
/// Every signal's findings for the request, each signal measured at most once however many questions draw on it.
/// </summary>
/// <remarks>
/// Scoped, so findings last as long as the request, and a page answering several questions measures each signal once.
/// Not safe for two questions to use at the same time, which is why questions are answered one after another.
/// </remarks>
public class SignalFindings
{
    private readonly IReadOnlyDictionary<string, ISignal> _signals;
    private readonly Dictionary<string, IReadOnlyList<SignalFinding>> _measured = new(StringComparer.Ordinal);

    public SignalFindings(IEnumerable<ISignal> signals)
    {
        // Throws on a repeated id, which is a mistake in code rather than anything a request could cause
        _signals = signals.ToDictionary(s => s.Definition.Id, StringComparer.Ordinal);
    }

    /// <summary>A signal's findings about one subject, measuring the signal first where it has not been yet.</summary>
    public async Task<IReadOnlyList<SignalFinding>> For(string signalId, SignalSubject subject)
    {
        if (!_measured.TryGetValue(signalId, out var findings))
        {
            if (!_signals.TryGetValue(signalId, out var signal))
                throw new InvalidOperationException($"No signal is registered with the id {signalId}.");

            findings = await signal.Measure();
            _measured[signalId] = findings;
        }

        return findings
            .Where(f => f.Subject == subject)
            .ToList()
            .AsReadOnly();
    }

    /// <summary>Several signals' findings about one subject, in the order the signals are given.</summary>
    public async Task<IReadOnlyList<SignalFinding>> For(IEnumerable<string> signalIds, SignalSubject subject)
    {
        var findings = new List<SignalFinding>();
        foreach (var signalId in signalIds)
            findings.AddRange(await For(signalId, subject));

        return findings.AsReadOnly();
    }
}
