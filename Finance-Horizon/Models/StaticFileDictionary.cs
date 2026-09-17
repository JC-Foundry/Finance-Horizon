using JC.FileStorage.Models;

namespace Finance_Horizon.Models;

/// <summary>
/// The documents read from the static file root, which is put in place at deploy time.
/// </summary>
/// <remarks>
/// Each names the file marked <c>-current</c>, so a previous or upcoming version can sit beside it without being served.
/// Publishing a new version is renaming which file is current, rather than overwriting the one people are reading.
/// </remarks>
public static class StaticFileDictionary
{
    public static readonly StaticFile PrivacyPolicy = new("privacy-policy-current.md");

    public static readonly StaticFile TermsOfService = new("terms-of-service-current.md");
}
