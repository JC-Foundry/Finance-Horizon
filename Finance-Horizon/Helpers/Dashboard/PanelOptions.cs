using System.Text.Json;
using System.Text.Json.Serialization;
using Finance_Horizon.Models.InputModels;
using Finance_Horizon.Models.Reports;

namespace Finance_Horizon.Helpers.Dashboard;

/// <summary>What a report panel was pinned to, as it is stored.</summary>
/// <param name="Range">A range's slug, such as <c>6m</c>, or null to follow the report's default.</param>
/// <param name="Options">Each of the report's own choices, keyed by the option's name.</param>
public sealed record PanelOptions(string? Range, Dictionary<string, string>? Options);

/// <summary>
/// Turning a report's filter into what a panel stores, and back.
/// </summary>
/// <remarks>
/// Everything is checked against the report's own definition, using the same <see cref="ReportRange.TryParse"/>,
/// <see cref="ReportDefinition.Offers"/> and <see cref="ReportOption.Allows"/> that the report service uses when a
/// filter arrives from a form. Checking on the way in means nothing invalid is ever stored; the report service still
/// falls back on the way out, so a range a report stops offering, or an option it stops declaring, quietly becomes the
/// default rather than breaking a panel.
/// <para>
/// A value is stored because it was chosen, not because it differs from the default. A panel pinned to twelve months
/// stays on twelve months even if the report's default moves, which is the whole point of pinning one.
/// </para>
/// <para>
/// Accounts and payments are deliberately not stored yet. The shape takes them whenever their picker is worth
/// reproducing outside a chart, and that will need no change to the column.
/// </para>
/// </remarks>
public static class PanelOptionsHelper
{
    private static readonly JsonSerializerOptions Json = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>Whether a report has anything a panel could be pinned to.</summary>
    public static bool CanConfigure(ReportDefinition definition)
        => definition.HasRange || definition.Options.Count > 0;

    /// <summary>
    /// What a panel stores for a filter, or null where nothing worth storing was chosen.
    /// </summary>
    /// <remarks>
    /// Anything the report does not offer is dropped rather than refused, exactly as the report service drops it, so
    /// the two can never disagree about what a filter means.
    /// </remarks>
    public static string? Serialise(ReportDefinition definition, ReportFilterInput input)
    {
        var range = ReportRange.TryParse(input.Range, out var requested) && definition.Offers(requested)
            ? requested.Slug
            : null;

        var options = definition.Options
            .Where(option => input.Options.TryGetValue(option.Key, out var value) && option.Allows(value))
            .ToDictionary(option => option.Key, option => input.Options[option.Key]);

        return range is null && options.Count == 0
            ? null
            : JsonSerializer.Serialize(new PanelOptions(range, options.Count == 0 ? null : options), Json);
    }

    /// <summary>
    /// The filter a panel was pinned to, ready for the report service to build from.
    /// </summary>
    /// <remarks>
    /// Anything unreadable is treated as nothing pinned. A panel drawing its report at the defaults is a far better
    /// answer to a stored value that cannot be understood than a page that will not load.
    /// </remarks>
    public static ReportFilterInput ToFilter(string reportId, string? stored)
    {
        var filter = new ReportFilterInput { ReportId = reportId };

        if (string.IsNullOrWhiteSpace(stored))
            return filter;

        PanelOptions? options;
        try
        {
            options = JsonSerializer.Deserialize<PanelOptions>(stored, Json);
        }
        catch (JsonException)
        {
            return filter;
        }

        if (options is null)
            return filter;

        filter.Range = options.Range;

        if (options.Options is not null)
            filter.Options = new Dictionary<string, string>(options.Options);

        return filter;
    }
}
