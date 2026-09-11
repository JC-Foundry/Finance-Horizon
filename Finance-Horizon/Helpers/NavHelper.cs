using Finance_Horizon.Enums;
using Finance_Horizon.Models;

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
    public const string HistoryIndexPage = "/History/Index";
    public const string SettingsIndexPage = "/Settings/Index";
    public const string AccountsPage = "/Settings/Accounts/Index";

    // The folder is hyphenated so the URL falls out of it, with LowercaseUrls doing the casing.
    public const string RecurringPaymentsPage = "/Settings/Recurring-Payments/Index";
    public const string PreferencesPage = "/Settings/Preferences";
    // Behind the top bar's Record Snapshot button: the overview, which leads into the recorder itself.
    public const string SnapshotsIndexPage = "/Snapshots/Index";

    /// <summary>The four sections in the top bar, in order.</summary>
    public static IReadOnlyList<NavLink> Sections { get; } =
    [
        new("Dashboard", "bi bi-speedometer2", DashboardPage),
        new("Reports", "bi bi-bar-chart-line", ReportsIndexPage),
        new("History", "bi bi-clock-history", HistoryIndexPage),
        new("Settings", "bi bi-gear", SettingsIndexPage)
    ];

    /// <summary>The rail for a section, empty where the section has none.</summary>
    public static IReadOnlyList<NavLink> RailFor(ViewSection section) => section switch
    {
        ViewSection.Reports =>
        [
            new("Overview", "bi bi-grid", ReportsIndexPage)
        ],
        ViewSection.History =>
        [
            new("Overview", "bi bi-grid", HistoryIndexPage)
        ],
        ViewSection.Settings =>
        [
            new("Overview", "bi bi-grid", SettingsIndexPage),
            new("Accounts", "bi bi-wallet2", AccountsPage),
            new("Recurring Payments", "bi bi-arrow-repeat", RecurringPaymentsPage),
            new("Preferences", "bi bi-sliders", PreferencesPage)
        ],
        _ => []
    };

    /// <summary>The section a page belongs to, for the top bar's active state.</summary>
    public static bool IsSectionActive(ViewSection current, NavLink section) => section.Page switch
    {
        DashboardPage => current is ViewSection.Dashboard,
        ReportsIndexPage => current is ViewSection.Reports,
        HistoryIndexPage => current is ViewSection.History,
        SettingsIndexPage => current is ViewSection.Settings,
        _ => false
    };
}
