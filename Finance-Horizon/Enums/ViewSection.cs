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

    /// <summary>
    /// Recording a snapshot: the action behind the top bar's Record Snapshot button rather than one of its sections, so
    /// it carries no rail.
    /// </summary>
    Snapshots
}

public static class ViewSectionExtensions
{
    public static bool HasLeftSidebar(this ViewSection section)
        => section is ViewSection.Reports or ViewSection.History or ViewSection.Settings;

    /// <summary>
    /// Whether a page carries the snapshot prompt: every application page, but never a public one, and never the snapshot
    /// pages the prompt leads to.
    /// </summary>
    public static bool ShowsSnapshotPrompt(this ViewSection section)
        => section is not (ViewSection.Public or ViewSection.Snapshots);
}
