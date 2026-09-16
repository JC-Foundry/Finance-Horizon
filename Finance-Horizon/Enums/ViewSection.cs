namespace Finance_Horizon.Enums;

public enum ViewSection
{
    /// <summary>
    /// The landing page and anything else public-facing. Carries the same top bar as every other
    /// page — only the body differs, since marketing sections bring their own vertical rhythm and
    /// would double up against the padding an app page needs.
    /// </summary>
    Public,
    Dashboard,
    Reports,

    /// <summary>
    /// Plain answers to questions about someone's money. A section of its own rather than a page of Reports: it
    /// interprets rather than drills down, and like the Dashboard it has nothing to configure and so needs no rail.
    /// </summary>
    Verdicts,
    History,
    Settings,

    /// <summary>An app page belonging to no section, such as recording a snapshot.</summary>
    Other
}

public static class ViewSectionExtensions
{
    public static bool HasLeftSidebar(this ViewSection section)
        => section is ViewSection.Reports or ViewSection.History or ViewSection.Settings;
}
