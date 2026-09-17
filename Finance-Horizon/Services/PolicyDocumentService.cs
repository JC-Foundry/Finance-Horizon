using Finance_Horizon.Models;
using JC.Content.Conversion.Services;
using JC.Content.Helpers;
using JC.FileStorage.Models;
using JC.FileStorage.Services;

namespace Finance_Horizon.Services;

/// <summary>
/// Reads a policy document from the static file root and turns it into HTML ready to render.
/// </summary>
/// <remarks>
/// Documents are written in Markdown and put in place at deploy time, so nothing here stores or edits them. They are
/// sanitised on the way out because there is no write path to sanitise at: the converter already strips raw HTML from
/// the Markdown, and the sanitiser is what keeps rendering the result unencoded safe if that ever changes.
/// </remarks>
public class PolicyDocumentService
{
    /// <summary>How the date a document last changed is written.</summary>
    private const string LastUpdatedFormat = "d MMMM yyyy";

    private readonly StaticFileCache _files;
    private readonly ContentConverter _converter;
    private readonly ILogger<PolicyDocumentService> _logger;

    public PolicyDocumentService(StaticFileCache files,
        ContentConverter converter,
        ILogger<PolicyDocumentService> logger)
    {
        _files = files;
        _converter = converter;
        _logger = logger;
    }

    /// <summary>
    /// A document ready to render, or null where it is missing, unreadable or empty.
    /// </summary>
    /// <remarks>
    /// The date is the file's own last write time, so replacing the file is the only thing needed to change it.
    /// </remarks>
    public async Task<PolicyDocument?> GetDocument(StaticFile document, CancellationToken cancellationToken = default)
    {
        var response = await _files.GetStaticFileText(document.FileName, cancellationToken, document.SubFolders);
        if (!response.Result)
        {
            _logger.LogWarning("Unable to read the policy document {FileName}: {Reason}",
                document.FileName, response.ErrorMessage);
            return null;
        }

        var html = ContentSanitiser.SanitiseContent(_converter.MarkdownToHtml(response.FileContentText));
        if (html is null)
        {
            _logger.LogWarning("The policy document {FileName} has nothing in it.", document.FileName);
            return null;
        }

        return new PolicyDocument(html, response.File?.LastModified(LastUpdatedFormat));
    }
}
