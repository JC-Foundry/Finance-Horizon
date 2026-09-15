using Finance_Horizon.Abstractions;
using Finance_Horizon.Models.Verdicts;

namespace Finance_Horizon.Services.Verdicts;

/// <summary>
/// The question catalogue, and the answers to it.
/// </summary>
/// <remarks>
/// The registered questions are the catalogue, as the registered report builders are the report catalogue.
/// </remarks>
public class VerdictService
{
    private readonly IReadOnlyList<IVerdictQuestion> _questions;

    public VerdictService(IEnumerable<IVerdictQuestion> questions)
    {
        _questions = questions.ToList().AsReadOnly();

        // Throws on a repeated id, which is a mistake in code rather than anything a request could cause
        _ = _questions.ToDictionary(q => q.Definition.Id, StringComparer.Ordinal);

        Catalogue = _questions.Select(q => q.Definition).ToList().AsReadOnly();
    }

    /// <summary>Every question there is, in the order they were registered.</summary>
    public IReadOnlyList<QuestionDefinition> Catalogue { get; }

    /// <summary>Every question answered, in catalogue order.</summary>
    public async Task<IReadOnlyList<VerdictAnswer>> AnswerAll()
    {
        // One after another rather than together: questions share the request's findings, which are not safe to measure
        // from two places at once
        var answers = new List<VerdictAnswer>();
        foreach (var question in _questions)
            answers.Add(await question.Answer());

        return answers.AsReadOnly();
    }
}
