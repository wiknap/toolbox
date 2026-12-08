using Microsoft.AspNetCore.Http;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>
/// Path matching as single-page app routers do it: case-insensitive, a trailing slash ignored, and an entry
/// ending in "/*" covering its own address and everything under it.
/// </summary>
internal static class AppPaths
{
    internal static bool IsAppPath(IEnumerable<string> entries, PathString path)
    {
        var value = Normalize(path);
        return entries.Any(entry => Covers(entry, value));
    }

    /// <summary>
    /// Where a redirected address goes. Null for any other address and for the target itself, so a redirect
    /// can never point at itself.
    /// </summary>
    internal static string? RedirectTarget(IReadOnlyDictionary<string, string> redirects, PathString path)
    {
        var value = Normalize(path);
        foreach (var (entry, target) in redirects)
        {
            if (Covers(entry, value) && !value.Equals(target, StringComparison.OrdinalIgnoreCase))
                return target;
        }

        return null;
    }

    /// <summary>A path joined to the home URL with one slash; an absolute URL is returned as it is.</summary>
    internal static string ToAbsoluteUrl(string homeUrl, string path)
        => Uri.TryCreate(path, UriKind.Absolute, out _) && !path.StartsWith('/') ? path : homeUrl.TrimEnd('/') + path;

    private static string Normalize(PathString path)
    {
        var value = path.Value ?? "/";
        return value.Length > 1 ? value.TrimEnd('/') : value;
    }

    private static bool Covers(string entry, string value)
        => entry.EndsWith("/*", StringComparison.Ordinal)
            ? value.Equals(entry[..^2], StringComparison.OrdinalIgnoreCase)
                || value.StartsWith(entry[..^1], StringComparison.OrdinalIgnoreCase)
            : value.Equals(entry, StringComparison.OrdinalIgnoreCase);
}
