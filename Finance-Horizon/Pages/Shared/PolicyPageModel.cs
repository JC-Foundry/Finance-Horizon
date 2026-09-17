using Finance_Horizon.Models;
using Finance_Horizon.Services;
using JC.FileStorage.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Finance_Horizon.Pages.Shared;

/// <summary>
/// Every policy page's model, so a page only says which document it shows.
/// </summary>
/// <remarks>
/// A document that is missing, unreadable or empty answers not found, rather than a page with a title and nothing under
/// it.
/// </remarks>
public abstract class PolicyPageModel : PageModel
{
    /// <summary>The partial every policy page is drawn with.</summary>
    public const string DocumentPartial = "_PolicyDocument";

    private readonly PolicyDocumentService _documents;

    protected PolicyPageModel(PolicyDocumentService documents)
    {
        _documents = documents;
    }

    /// <summary>Which document this page shows.</summary>
    protected abstract StaticFile Source { get; }

    /// <summary>The document, ready to render. Set once the page has been found.</summary>
    public PolicyDocument Document { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (await _documents.GetDocument(Source, cancellationToken) is not { } document)
            return NotFound();

        Document = document;
        return Page();
    }
}
