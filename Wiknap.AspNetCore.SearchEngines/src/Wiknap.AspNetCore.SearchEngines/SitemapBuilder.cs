using System.Globalization;
using System.Xml.Linq;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>Builds a sitemap.xml (sitemaps.org protocol 0.9) listing absolute page URLs.</summary>
public sealed class SitemapBuilder
{
    private static readonly XNamespace Namespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    private readonly List<(string Url, DateTimeOffset? LastModified)> _urls = [];

    /// <param name="url">The page's absolute URL.</param>
    /// <param name="lastModified">When the page last changed; written as its UTC date.</param>
    public SitemapBuilder AddUrl(string url, DateTimeOffset? lastModified = null)
    {
        _urls.Add((url, lastModified));
        return this;
    }

    public SitemapBuilder AddUrls(IEnumerable<string> urls)
    {
        _urls.AddRange(urls.Select(url => (url, (DateTimeOffset?)null)));
        return this;
    }

    public string Build()
    {
        var urlSet = new XElement(Namespace + "urlset", _urls.Select(entry => new XElement(Namespace + "url",
            new XElement(Namespace + "loc", entry.Url),
            entry.LastModified is { } lastModified
                ? new XElement(Namespace + "lastmod", lastModified.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
                : null)));

        // XDocument.ToString() leaves the declaration out.
        return new XDeclaration("1.0", "UTF-8", null) + "\n" + urlSet;
    }
}
