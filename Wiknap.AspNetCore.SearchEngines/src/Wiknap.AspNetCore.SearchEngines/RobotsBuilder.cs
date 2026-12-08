using System.Text;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>Builds a robots.txt with a single group for every crawler (<c>User-agent: *</c>).</summary>
public sealed class RobotsBuilder
{
    private readonly List<string> _disallowedPaths = [];
    private string? _sitemapUrl;

    public RobotsBuilder Disallow(string path)
    {
        _disallowedPaths.Add(path);
        return this;
    }

    public RobotsBuilder Disallow(IEnumerable<string> paths)
    {
        _disallowedPaths.AddRange(paths);
        return this;
    }

    public RobotsBuilder Sitemap(string url)
    {
        _sitemapUrl = url;
        return this;
    }

    public string Build()
    {
        var robots = new StringBuilder("User-agent: *\n");
        foreach (var path in _disallowedPaths)
            robots.Append("Disallow: ").Append(path).Append('\n');

        if (_sitemapUrl is not null)
            robots.Append('\n').Append("Sitemap: ").Append(_sitemapUrl).Append('\n');

        return robots.ToString();
    }
}
