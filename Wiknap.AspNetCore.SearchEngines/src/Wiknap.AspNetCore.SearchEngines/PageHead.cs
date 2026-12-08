using System.Text.Json.Nodes;

namespace Wiknap.AspNetCore.SearchEngines;

/// <summary>
/// A page's own head, for crawlers and link previews that never run the app: its title, description,
/// canonical address, Open Graph tags and structured data. Every value is encoded when it is written.
/// </summary>
public sealed record PageHead
{
    public required string Title { get; init; }

    public string? Description { get; init; }

    /// <summary>The page's canonical address, as a path under the home URL or an absolute URL.</summary>
    public string? CanonicalPath { get; init; }

    /// <summary>The image a link preview shows, as a path under the home URL or an absolute URL.</summary>
    public string? ImageUrl { get; init; }

    /// <summary>The Open Graph type: "website", "product", "article".</summary>
    public string OpenGraphType { get; init; } = "website";

    /// <summary>schema.org objects, each written as its own JSON-LD script.</summary>
    public IReadOnlyList<JsonObject> StructuredData { get; init; } = [];
}
