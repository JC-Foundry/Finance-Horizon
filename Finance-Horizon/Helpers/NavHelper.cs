using FH.Data.Helpers;
using Finance_Horizon.Enums;
using Finance_Horizon.Models;
using Microsoft.AspNetCore.Routing;

namespace Finance_Horizon.Helpers;

/// <summary>
/// The application's navigation: the sections in the top bar, and the rail belonging to each one.
/// </summary>
/// <remarks>
/// Static because navigation is a fixed structure rather than per-user state. The one entry that
/// cannot live here is Account Settings, whose URL is built from CAP's configured host — the Settings
/// rail appends it itself.
/// </remarks>
public static class NavHelper
{
    public const string DashboardPage = "/Dashboard";
    public const string ReportsIndexPage = "/Reports/Index";
    public const string ReportsAccountsPage = "/Reports/Accounts";
    public const string ReportsMovementPage = "/Reports/Movement";
    public const string ReportsRecurringPaymentsPage = "/Reports/Recurring-Payments/Index";
    public const string ReportsProjectionsPage = "/Reports/Projections";

    // A section of its own rather than a page of Reports, so it sits at the root
    public const string VerdictsPage = "/Verdicts";
    public const string HistoryIndexPage = "/History/Index";
    public const string ImportHistoryPage = "/History/Import";
    public const string ManageHistoryPage = "/History/Manage";
    public const string SettingsIndexPage = "/Settings/Index";
    public const string AccountsPage = "/Settings/Accounts/Index";

    // The folder is hyphenated so the URL falls out of it, with LowercaseUrls doing the casing.
    public const string RecurringPaymentsPage = "/Settings/Recurring-Payments/Index";
    public const string PreferencesPage = "/Settings/Preferences";
    // Behind the top bar's Record Snapshot button: the overview, which leads into the recorder itself.
    public const string SnapshotsIndexPage = "/Snapshots/Index";

    /// <summary>The sections in the top bar, in order.</summary>
    /// <remarks>
    /// Financial Verdicts sits beside Reports because it answers questions rather than listing figures, and like the
    /// Dashboard it carries no rail. It is a section rather than a page of Reports so that reaching it is never a
    /// drill-down.
    /// </remarks>
    public static IReadOnlyList<NavLink> Sections { get; } =
    [
        // Declares its route values in full, so returning from the editor's own address drops the mode rather than
        // regenerating it. Link generation otherwise reuses what is already on the address.
        new("Dashboard", "bi bi-speedometer2", DashboardPage) { ExactRouteValues = true },
        new("Reports", "bi bi-bar-chart-line", ReportsIndexPage),
        new("Financial Verdicts", "bi bi-patch-question", VerdictsPage),
        new("History", "bi bi-clock-history", HistoryIndexPage),
        new("Settings", "bi bi-gear", SettingsIndexPage)
    ];

    /// <summary>The rail for a section, empty where the section has none.</summary>
    /// <param name="section">The section being stood in.</param>
    /// <param name="routeValues">
    /// The request's route values, which History reads its year from. A rail is built from the address
    /// rather than from the page rendering it, so the year is taken here rather than passed down.
    /// </param>
    /// <param name="accountManageUrl">
    /// Where CAP's account pages live, which Settings ends with. Passed in because it is built at runtime
    /// from configured hosts, and is the one entry this class cannot know on its own. Omitting it leaves
    /// that entry off rather than rendering one that goes nowhere.
    /// </param>
    /// <remarks>
    /// A rail is described here in full, dividers included, so the desktop rail and the mobile panel render
    /// the same thing from the same list rather than each assembling it.
    /// </remarks>
    public static IReadOnlyList<NavLink> RailFor(ViewSection section,
        RouteValueDictionary? routeValues = null,
        string? accountManageUrl = null)
        => section switch
    {
        // The overview, then each page of reports. A page not built yet has no page behind it, so its entry draws
        // disabled until it has.
        ViewSection.Reports =>
        [
            new("Overview", "bi bi-grid", ReportsIndexPage),
            ..Models.Reports.ReportPages.All.Select(page => new NavLink(page.Title, page.Icon, page.Page))
        ],
        ViewSection.History => HistoryRail(routeValues),
        ViewSection.Settings => SettingsRail(accountManageUrl),
        _ => []
    };

    /// <summary>
    /// Settings' rail, ending at CAP where the account itself is managed.
    /// </summary>
    /// <remarks>
    /// That last entry exists because Settings collects an expectation it cannot meet on its own: people
    /// look there for their password, their email address and two-factor, none of which this application
    /// owns. The avatar menu offers the same destination, and the two must carry the same label.
    /// </remarks>
    private static IReadOnlyList<NavLink> SettingsRail(string? accountManageUrl)
    {
        List<NavLink> rail =
        [
            new("Overview", "bi bi-grid", SettingsIndexPage),
            new("Accounts", "bi bi-wallet2", AccountsPage),
            new("Recurring Payments", "bi bi-arrow-repeat", RecurringPaymentsPage),
            new("Preferences", "bi bi-sliders", PreferencesPage)
        ];

        if (string.IsNullOrWhiteSpace(accountManageUrl))
            return rail;

        rail.Add(NavLink.Divider);
        rail.Add(new NavLink("Account Settings", "bi bi-person-gear", Href: accountManageUrl));

        return rail;
    }

    /// <summary>
    /// History's rail: this year, the pages that act on the record, then the years themselves.
    /// </summary>
    /// <remarks>
    /// Every entry has a page behind it. An entry given none renders as disabled rather than as a link to an
    /// address that does not resolve, which is how these two sat before their pages existed.
    /// </remarks>
    private static IReadOnlyList<NavLink> HistoryRail(RouteValueDictionary? routeValues)
    {
        var years = GetYearNavigation(RequestedYear(routeValues));

        List<NavLink> rail =
        [
            // Carries no year, and so is current exactly where the address carries none. The page redirects
            // the current year's own address to the bare one, which is what makes that the whole rule.
            new("This Year", "bi bi-calendar-check", HistoryIndexPage) { ExactRouteValues = true },
            NavLink.Divider,
            new("Import History", "bi bi-upload", ImportHistoryPage),
            new("Manage History", "bi bi-eraser", ManageHistoryPage),
            NavLink.Divider
        ];

        rail.AddRange(years.Years.Select(year =>
            new NavLink(year.ToString(), "bi bi-calendar3", HistoryIndexPage)
            {
                RouteValues = new Dictionary<string, string> { [YearRouteKey] = year.ToString() },
                ExactRouteValues = true
            }));

        return rail;
    }

    /// <summary>
    /// The route values to generate a link's address from.
    /// </summary>
    /// <remarks>
    /// Link generation reuses the values already on the address, so an entry pointing at the bare page
    /// would silently regenerate the year page it was clicked from. An entry declaring its route values in
    /// full therefore also clears the ones it does not declare: an empty value drops an optional segment.
    /// </remarks>
    public static IDictionary<string, string> RouteDataFor(NavLink link, RouteValueDictionary routeValues)
    {
        if (!link.ExactRouteValues)
            return link.RouteValues;

        var data = new Dictionary<string, string>(link.RouteValues, StringComparer.OrdinalIgnoreCase);

        foreach (var key in routeValues.Keys.Where(k => !ReservedRouteKeys.Contains(k)))
            data.TryAdd(key, string.Empty);

        return data;
    }

    /// <summary>The year the address carries, or null where it carries none.</summary>
    public static int? RequestedYear(RouteValueDictionary? routeValues)
        => int.TryParse(routeValues?[YearRouteKey]?.ToString(), out var year) ? year : null;

    /// <summary>How many years either side of the one being viewed the History rail offers.</summary>
    private const int YearNavRadius = 3;

    /// <summary>
    /// The years the History rail shows, and which one is being looked at.
    /// </summary>
    /// <param name="requestedYear">
    /// The year from the address, or null for the bare index. Out of range is clamped rather than refused.
    /// </param>
    /// <remarks>
    /// A window of <see cref="YearNavRadius"/> years either side of the one in view, slid rather than
    /// trimmed when it meets either end, so it keeps its width wherever it sits in the range.
    /// <para>
    /// The bare index is the one case that is not simply centred on the year it shows. "This Year" already
    /// is the current year, so the numbered years stop one short of it and the window runs behind it.
    /// Asking for a year lifts that ceiling, which is what brings the current year back among them.
    /// </para>
    /// <para>
    /// Navigation rather than a date rule, which is why it sits here and not with the snapshot window in
    /// the data library: nothing outside a page has any use for it.
    /// </para>
    /// </remarks>
    public static YearNavigation GetYearNavigation(int? requestedYear)
    {
        // Local rather than UTC: a year boundary is a matter of where the person is, not where a server is
        var currentYear = DateTime.Now.Year;

        var viewingYear = Math.Clamp(requestedYear ?? currentYear, DateHelper.MinYear, currentYear);

        // The current year is This Year whether or not the address names it, so /history/{current year}
        // reads as the index rather than as one of the numbered years
        var isThisYear = viewingYear == currentYear;

        var ceiling = isThisYear ? currentYear - 1 : currentYear;
        var anchor = isThisYear ? currentYear - 1 : viewingYear;

        var first = anchor - YearNavRadius;
        var last = anchor + YearNavRadius;

        // Slid, not trimmed: running past one end pushes the same distance onto the other
        if (last > ceiling)
        {
            first -= last - ceiling;
            last = ceiling;
        }

        if (first < DateHelper.MinYear)
        {
            last += DateHelper.MinYear - first;
            first = DateHelper.MinYear;
        }

        // Both ends were pushed, so the range is narrower than the window and cannot fill it
        if (last > ceiling)
            last = ceiling;

        var years = new List<int>();
        for (var year = last; year >= first; year--)
            years.Add(year);

        return new YearNavigation(years.AsReadOnly(), viewingYear, isThisYear);
    }

    /// <summary>
    /// Whether a rail entry is the page being looked at.
    /// </summary>
    /// <remarks>
    /// A page path alone is not enough once one page serves several addresses. History is <c>/history</c>
    /// and <c>/history/{year}</c>, and every year entry shares that path, so matching on the path would
    /// light all of them at once. An entry is current when its route values are exactly the ones the
    /// request carries: none for This Year, one year for a year entry.
    /// </remarks>
    public static bool IsCurrent(NavLink link, RouteValueDictionary routeValues)
    {
        if (link.Page is null
            || !string.Equals(link.Page, routeValues[PageRouteKey] as string, StringComparison.OrdinalIgnoreCase))
            return false;

        // Everything else matches on its page alone, as it always has. Only entries sharing a page need
        // more, and demanding it of the rest would stop a section link matching once its page took a
        // route value.
        if (!link.ExactRouteValues)
            return true;

        var current = routeValues
            .Where(v => !ReservedRouteKeys.Contains(v.Key) && v.Value is not null)
            .ToDictionary(v => v.Key, v => v.Value!.ToString(), StringComparer.OrdinalIgnoreCase);

        // Both ways round: an entry declaring nothing must not match an address carrying a year, and one
        // declaring a year must not match the bare page.
        return current.Count == link.RouteValues.Count
               && link.RouteValues.All(declared =>
                   current.TryGetValue(declared.Key, out var value)
                   && string.Equals(value, declared.Value, StringComparison.OrdinalIgnoreCase));
    }

    private const string PageRouteKey = "page";
    private const string YearRouteKey = "year";

    // What routing puts in alongside a page's own template values, and so plays no part in telling two
    // addresses of the same page apart.
    private static readonly HashSet<string> ReservedRouteKeys =
        new(StringComparer.OrdinalIgnoreCase) { PageRouteKey, "handler", "area", "controller", "action" };

    /// <summary>The section a page belongs to, for the top bar's active state.</summary>
    public static bool IsSectionActive(ViewSection current, NavLink section) => section.Page switch
    {
        DashboardPage => current is ViewSection.Dashboard,
        ReportsIndexPage => current is ViewSection.Reports,
        VerdictsPage => current is ViewSection.Verdicts,
        HistoryIndexPage => current is ViewSection.History,
        SettingsIndexPage => current is ViewSection.Settings,
        _ => false
    };
}
