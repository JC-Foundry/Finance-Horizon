namespace Finance_Horizon.Models.InputModels;

/// <summary>
/// A report's filter as its form posts it, before it is checked against the report's definition.
/// </summary>
/// <remarks>
/// Every value is only a request. A range the report does not offer falls back to its default, an option value it does
/// not declare falls back to that option's default, and chosen ids can only narrow a report to what the user's own
/// data holds.
/// </remarks>
public class ReportFilterInput
{
    public string ReportId { get; set; } = string.Empty;

    /// <summary>A range's slug, such as <c>6m</c>.</summary>
    public string? Range { get; set; }

    public List<string> Accounts { get; set; } = [];

    public List<string> Payments { get; set; } = [];

    /// <summary>Each option's value, keyed by the option's name.</summary>
    public Dictionary<string, string> Options { get; set; } = new();
}
