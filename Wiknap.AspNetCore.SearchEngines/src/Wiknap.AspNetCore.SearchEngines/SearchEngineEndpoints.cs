using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Wiknap.AspNetCore.SearchEngines;

public static class SearchEngineEndpoints
{
    private const string Html = "text/html; charset=utf-8";
    private const string PlainText = "text/plain; charset=utf-8";
    private const string Xml = "application/xml; charset=utf-8";

    /// <summary>
    /// Maps /robots.txt everywhere and /sitemap.xml in production only: every other environment answers
    /// <c>Disallow: /</c>, so a test copy of the site never ends up in search results. Both are anonymous,
    /// which an authorization fallback policy would otherwise answer with 401.
    /// </summary>
    public static WebApplication MapSearchEngineFiles(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (!app.Environment.IsProduction())
        {
            var closedRobots = new RobotsBuilder().Disallow("/").Build();
            app.MapGet("/robots.txt", () => Results.Text(closedRobots, PlainText)).AllowAnonymous();
            return app;
        }

        var options = app.Services.GetRequiredService<IOptions<SearchEngineOptions>>().Value;
        var robots = new RobotsBuilder()
            .Disallow(options.DisallowedPaths)
            .Sitemap(AppPaths.ToAbsoluteUrl(options.HomeUrl, "/sitemap.xml"))
            .Build();

        app.MapGet("/robots.txt", () => Results.Text(robots, PlainText)).AllowAnonymous();
        app.MapGet("/sitemap.xml", async (HttpContext context, CancellationToken ct) =>
            {
                var sitemap = new SitemapBuilder()
                    .AddUrls(options.IndexedPaths.Select(path => AppPaths.ToAbsoluteUrl(options.HomeUrl, path)));
                if (context.RequestServices.GetService<ISitemapSource>() is { } source)
                {
                    await foreach (var entry in source.GetEntriesAsync(ct))
                        sitemap.AddUrl(AppPaths.ToAbsoluteUrl(options.HomeUrl, entry.Path), entry.LastModified);
                }

                return Results.Text(sitemap.Build(), Xml);
            })
            .AllowAnonymous();

        return app;
    }

    /// <summary>
    /// Every address without an endpoint or a file of its own gets index.html, so the app can show its page,
    /// with a status that tells search engines whether there is one. In order: a configured redirect answers
    /// 301; an <see cref="IPageHeadResolver"/>, if one is registered, finds the page (200 and the page's own
    /// head), misses it (404), moves it (301) or leaves it; then an address in AppPaths gets 200 and any other
    /// 404 with the app's not-found page, instead of the blank 200 search engines count as a soft 404.
    /// index.html is read once, here. A missing file stops the host outside Development, where a dev server may
    /// serve the client instead; with a resolver, so does an index.html without the head markers.
    /// </summary>
    public static WebApplication MapSpaFallback(this WebApplication app, string indexFile = "index.html")
    {
        ArgumentNullException.ThrowIfNull(app);

        var index = app.Environment.WebRootFileProvider.GetFileInfo(indexFile);
        if (!index.Exists)
        {
            if (!app.Environment.IsDevelopment())
                throw new InvalidOperationException($"{indexFile} is missing from the web root.");

            app.MapFallbackToFile($"/{indexFile}").AllowAnonymous();
            return app;
        }

        string html;
        using (var reader = new StreamReader(index.CreateReadStream()))
            html = reader.ReadToEnd();

        var options = app.Services.GetRequiredService<IOptions<SearchEngineOptions>>().Value;
        var hasResolver = app.Services.GetService<IServiceProviderIsService>()?.IsService(typeof(IPageHeadResolver)) == true;
        var template = hasResolver ? PageTemplate.Parse(html) : null;

        app.MapFallback(async (HttpContext context, CancellationToken ct) =>
            {
                var request = context.Request;
                if (AppPaths.RedirectTarget(options.Redirects, request.Path) is { } target)
                    return Results.Redirect(target + request.QueryString, permanent: true);

                var resolution = template is not null && context.RequestServices.GetService<IPageHeadResolver>() is { } resolver
                    ? await resolver.ResolveAsync(context, ct)
                    : PageResolution.NotHandled;

                return resolution switch
                {
                    PageResolution.FoundPage found when template is { } page =>
                        Results.Content(page.Render(found.Head, options.HomeUrl), Html),
                    PageResolution.MovedPage moved => Results.Redirect(moved.Location + request.QueryString, permanent: true),
                    PageResolution.MissingPage => Results.Content(html, Html, statusCode: StatusCodes.Status404NotFound),
                    _ => Results.Content(html, Html, statusCode: AppPaths.IsAppPath(options.AppPaths, request.Path)
                        ? StatusCodes.Status200OK
                        : StatusCodes.Status404NotFound),
                };
            })
            // Pages only, as MapFallbackToFile: a POST that missed its endpoint is the host's to answer.
            .WithMetadata(new HttpMethodMetadata([HttpMethods.Get, HttpMethods.Head]))
            .AllowAnonymous();

        return app;
    }

    /// <summary>
    /// An address that looks like a file (a dot in its last segment) and has none matches neither the SPA
    /// fallback nor any endpoint, so an authorization fallback policy would answer it with 401: every scanner
    /// probe and robots.txt look-alike. This answers 404 instead. A file that exists is served before routing.
    /// </summary>
    public static WebApplication MapMissingFileFallback(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapFallback("{*path:file}", () => Results.NotFound()).AllowAnonymous();
        return app;
    }
}
