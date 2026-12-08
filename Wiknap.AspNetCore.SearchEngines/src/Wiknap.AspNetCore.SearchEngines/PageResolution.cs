using Microsoft.AspNetCore.Http;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>What a site has at an address, as an <see cref="IPageHeadResolver"/> tells it.</summary>
public abstract record PageResolution
{
    /// <summary>The address is not the resolver's to decide: <see cref="SearchEngineOptions.AppPaths"/> do.</summary>
    public static readonly PageResolution NotHandled = new NotHandledPage();

    /// <summary>The app would show its not-found page: index.html with 404.</summary>
    public static readonly PageResolution Missing = new MissingPage();

    private PageResolution()
    {
    }

    /// <summary>The page exists: index.html with 200 and the page's own head.</summary>
    public static PageResolution Found(PageHead head) => new FoundPage(head);

    /// <summary>The page lives at another address now: a permanent redirect there, keeping the query.</summary>
    public static PageResolution MovedTo(string location) => new MovedPage(location);

    public sealed record FoundPage(PageHead Head) : PageResolution;

    public sealed record MovedPage(string Location) : PageResolution;

    public sealed record MissingPage : PageResolution;

    public sealed record NotHandledPage : PageResolution;
}

/// <summary>
/// Decides, per request, what a single-page app has at an address the server cannot tell from configuration
/// alone, such as a product page backed by a database row. Registered in the container; resolved per request.
/// </summary>
public interface IPageHeadResolver
{
    ValueTask<PageResolution> ResolveAsync(HttpContext context, CancellationToken ct);
}

/// <summary>A page the sitemap lists, as a path under the home URL.</summary>
public sealed record SitemapEntry(string Path, DateTimeOffset? LastModified = null);

/// <summary>Pages a sitemap lists beyond the configured IndexedPaths, read on every request for sitemap.xml.</summary>
public interface ISitemapSource
{
    IAsyncEnumerable<SitemapEntry> GetEntriesAsync(CancellationToken ct);
}
