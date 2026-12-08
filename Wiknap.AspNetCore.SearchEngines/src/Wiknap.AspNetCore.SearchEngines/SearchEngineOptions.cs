namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>What a site tells search engines. Paths are relative to <see cref="HomeUrl"/>.</summary>
public sealed class SearchEngineOptions
{
    public const string SectionName = "SearchEngines";

    /// <summary>The site's absolute address, for the sitemap, robots.txt and canonical links.</summary>
    public required string HomeUrl { get; init; }

    /// <summary>The pages worth finding in a search; with an <see cref="ISitemapSource"/>'s, the sitemap.</summary>
    public required string[] IndexedPaths { get; init; }

    /// <summary>
    /// The addresses the app has a page for, which get index.html with 200; any other gets it with 404 and the
    /// app's not-found page. An entry ending in "/*" also covers everything under it ("/zamow/*").
    /// </summary>
    public required string[] AppPaths { get; init; }

    /// <summary>Path prefixes production's robots.txt asks crawlers to skip. Crawling only: it closes nothing.</summary>
    public string[] DisallowedPaths { get; init; } = [];

    /// <summary>
    /// Addresses the app would only send on to another page, which get a permanent redirect there instead.
    /// Keys match like <see cref="AppPaths"/> entries; a redirect never applies to its own target.
    /// </summary>
    public IReadOnlyDictionary<string, string> Redirects { get; init; } = new Dictionary<string, string>();
}
