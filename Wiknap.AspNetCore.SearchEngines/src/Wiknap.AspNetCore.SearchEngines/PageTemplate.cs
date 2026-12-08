using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>
/// index.html, split where a page's head goes: the text of its <c>&lt;title&gt;</c>, and whatever sits between
/// the <c>&lt;!--head:start--&gt;</c> and <c>&lt;!--head:end--&gt;</c> comments (the site's default description and
/// the like), which a page's own tags replace. Parsed once; rendered per request.
/// </summary>
internal sealed class PageTemplate
{
    internal const string StartMarker = "<!--head:start-->";
    internal const string EndMarker = "<!--head:end-->";

    // Every value is written into HTML, so all of it is encoded; letters outside ASCII are left as they are
    // rather than turned into character references.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);

    // JavaScriptEncoder escapes <, > and & in every string, so no value can close the script it sits in.
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private readonly string _html;
    private readonly Range _title;
    private readonly Range _marked;

    private PageTemplate(string html, Range title, Range marked)
    {
        _html = html;
        _title = title;
        _marked = marked;
    }

    public static PageTemplate Parse(string html)
    {
        var titleOpen = html.IndexOf("<title>", StringComparison.OrdinalIgnoreCase);
        var titleClose = titleOpen < 0 ? -1 : html.IndexOf("</title>", titleOpen, StringComparison.OrdinalIgnoreCase);
        if (titleClose < 0)
            throw new InvalidOperationException("index.html has no <title>...</title> for a page's title.");

        var start = html.IndexOf(StartMarker, StringComparison.Ordinal);
        var end = start < 0 ? -1 : html.IndexOf(EndMarker, start, StringComparison.Ordinal);
        if (end < 0)
            throw new InvalidOperationException(
                $"index.html has no {StartMarker} ... {EndMarker} in its head for a page's own tags.");

        var title = (titleOpen + "<title>".Length)..titleClose;
        var marked = (start + StartMarker.Length)..end;
        if (title.Start.Value < marked.End.Value && marked.Start.Value < title.End.Value)
            throw new InvalidOperationException($"index.html's <title> sits between {StartMarker} and {EndMarker}.");

        return new PageTemplate(html, title, marked);
    }

    /// <summary>index.html with the page's title and tags in place of the defaults.</summary>
    public string Render(PageHead head, string homeUrl)
    {
        var tags = Tags(head, homeUrl);
        var title = Html.Encode(head.Title);

        // The later range first, so the earlier one's offsets still hold.
        return _title.Start.Value < _marked.Start.Value
            ? Replace(Replace(_html, _marked, tags), _title, title)
            : Replace(Replace(_html, _title, title), _marked, tags);
    }

    private static string Replace(string html, Range range, string value)
        => string.Concat(html.AsSpan(0, range.Start.Value), value, html.AsSpan(range.End.Value));

    private static string Tags(PageHead head, string homeUrl)
    {
        var canonical = head.CanonicalPath is null ? null : AppPaths.ToAbsoluteUrl(homeUrl, head.CanonicalPath);
        var image = head.ImageUrl is null ? null : AppPaths.ToAbsoluteUrl(homeUrl, head.ImageUrl);

        var tags = new StringBuilder("\n");
        AppendMeta(tags, "name", "description", head.Description);
        if (canonical is not null)
            tags.Append("    <link rel=\"canonical\" href=\"").Append(Html.Encode(canonical)).Append("\" />\n");
        AppendMeta(tags, "property", "og:type", head.OpenGraphType);
        AppendMeta(tags, "property", "og:title", head.Title);
        AppendMeta(tags, "property", "og:description", head.Description);
        AppendMeta(tags, "property", "og:url", canonical);
        AppendMeta(tags, "property", "og:image", image);
        foreach (var data in head.StructuredData)
            tags.Append("    <script type=\"application/ld+json\">").Append(data.ToJsonString(Json)).Append("</script>\n");

        return tags.Append("    ").ToString();
    }

    private static void AppendMeta(StringBuilder tags, string attribute, string name, string? content)
    {
        if (content is null)
            return;

        tags.Append("    <meta ").Append(attribute).Append("=\"").Append(name)
            .Append("\" content=\"").Append(Html.Encode(content)).Append("\" />\n");
    }
}
