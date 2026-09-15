using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Verdicts;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Reports;

/// <summary>
/// Plain answers to questions about someone's money, each with how it was reached.
/// </summary>
public class VerdictsModel : PageModel
{
    private readonly VerdictService _verdicts;

    public VerdictsModel(VerdictService verdicts)
    {
        _verdicts = verdicts;
    }

    /// <summary>Every question in the catalogue, answered.</summary>
    public IReadOnlyList<VerdictAnswer> Answers { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Answers = await _verdicts.AnswerAll();
    }
}
