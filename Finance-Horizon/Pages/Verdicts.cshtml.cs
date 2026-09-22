using Finance_Horizon.Models.Reports;
using Finance_Horizon.Models.Verdicts;
using Finance_Horizon.Services.Reports;
using Finance_Horizon.Services.Verdicts;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages;

/// <summary>
/// Plain answers to questions about someone's money, each with how it was reached.
/// </summary>
/// <remarks>
/// A section of its own rather than a page of Reports. Like the Dashboard it has nothing to configure, so it takes no
/// filters, carries no rail and never refreshes a part of itself.
/// </remarks>
public class VerdictsModel : PageModel
{
    private readonly VerdictService _verdicts;
    private readonly TrendService _trend;

    public VerdictsModel(VerdictService verdicts, TrendService trend)
    {
        _verdicts = verdicts;
        _trend = trend;
    }

    /// <summary>Every question in the catalogue, answered.</summary>
    public IReadOnlyList<VerdictAnswer> Answers { get; private set; } = [];

    /// <summary>
    /// Three readings of each type the user has open accounts of, as the Dashboard shows them.
    /// </summary>
    /// <remarks>
    /// The same rows the Dashboard draws, so the page opens on where each kind of money stands before it answers
    /// anything about it: which way it is heading, what the years look like, and whether it has held one level. They
    /// are a trend rather than a verdict, which is why they come from the trend service.
    /// </remarks>
    public IReadOnlyList<TrendRow> Rows { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Rows = await _trend.GetRows();
        Answers = await _verdicts.AnswerAll();
    }
}
