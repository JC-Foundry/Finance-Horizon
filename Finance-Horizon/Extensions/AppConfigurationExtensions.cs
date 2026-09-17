namespace Finance_Horizon.Extensions;

/// <summary>
/// The addresses the application reads from configuration, named in one place.
/// </summary>
public static class AppConfigurationExtensions
{
    /// <summary>The application's own public address.</summary>
    public const string ApplicationUrlKey = "Web:Route";

    /// <summary>The publisher's site, which the footer credits.</summary>
    public const string PublisherUrlKey = "Web:PublisherUrl";

    /// <summary>The application's own public address, or null where none is configured.</summary>
    public static string? ApplicationUrl(this IConfiguration config) => ValueOrNull(config[ApplicationUrlKey]);

    /// <summary>The publisher's site, or null where none is configured.</summary>
    public static string? PublisherUrl(this IConfiguration config) => ValueOrNull(config[PublisherUrlKey]);

    // A key present but left blank reads the same as one that is absent
    private static string? ValueOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
