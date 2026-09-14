using FH.Data.Enums;

namespace Finance_Horizon.Extensions;

/// <summary>
/// How an account type is drawn: its icon and the colour it is drawn in.
/// </summary>
/// <remarks>
/// Presentation only, which is why it sits here rather than beside the enum. FH.Data is a data library and
/// has no business knowing about an icon set.
/// <para>
/// Named for display rather than for the type because FH.Data already ships an <c>AccountTypeExtensions</c>,
/// and _ViewImports brings that namespace into every page.
/// </para>
/// </remarks>
public static class AccountDisplayExtensions
{
    /// <summary>A Bootstrap Icons class for the account type.</summary>
    public static string Icon(this AccountType accountType) => accountType switch
    {
        AccountType.Debit => "bi bi-bank",
        AccountType.Savings => "bi bi-piggy-bank",
        AccountType.Credit => "bi bi-credit-card-2-front",
        _ => "bi bi-wallet2"
    };

    /// <summary>
    /// The theme colour the account type is drawn in, as its token name: <c>primary</c> for <c>--color-primary</c>.
    /// </summary>
    /// <remarks>
    /// One mapping behind both the tone and a chart's series colour, so an account type reads as the same colour in
    /// the ledger and in a report. Success and danger are deliberately avoided, since the ledger already spends them
    /// on whether a month is recorded.
    /// </remarks>
    public static string ThemeColour(this AccountType accountType) => accountType switch
    {
        AccountType.Debit => "primary",
        AccountType.Savings => "tertiary",
        AccountType.Credit => "warning",
        _ => "secondary"
    };

    /// <summary>
    /// The design system tone the account type is drawn in.
    /// </summary>
    /// <remarks>
    /// Safe to build here, unlike a Tailwind utility: a tone is a component class shipped in the bundle, so it is
    /// present whatever the markup happens to scan to.
    /// </remarks>
    public static string Tone(this AccountType accountType) => $"tone-{accountType.ThemeColour()}";
}
