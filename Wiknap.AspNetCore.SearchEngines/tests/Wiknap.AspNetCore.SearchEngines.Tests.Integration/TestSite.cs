using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Integration;

/// <summary>
/// A host laid out like the apps that use the package: an authorization fallback policy that turns away anyone
/// not signed in (nobody is, here), a protected API, and the package's endpoints mapped after it. The web root
/// is a temporary folder holding the index.html each test gives.
/// </summary>
internal sealed class TestSite : IAsyncDisposable
{
    public const string HomeUrl = "https://shop.example/";

    public const string DefaultIndex = """
        <!DOCTYPE html>
        <html lang="pl">
        <head>
            <title>Sklep</title>
            <!--head:start-->
            <meta name="description" content="Domyślny opis" />
            <!--head:end-->
        </head>
        <body>index-stub</body>
        </html>
        """;

    private readonly WebApplication _app;
    private readonly string _webRoot;

    private TestSite(WebApplication app, string webRoot)
    {
        _app = app;
        _webRoot = webRoot;
        Client = app.GetTestClient();
    }

    public HttpClient Client { get; }

    public static async Task<TestSite> StartAsync(
        string environment, Action<IServiceCollection>? services = null, string index = DefaultIndex)
    {
        var webRoot = Directory.CreateTempSubdirectory("search-engines-").FullName;
        await File.WriteAllTextAsync(Path.Join(webRoot, "index.html"), index);

        try
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                EnvironmentName = environment, ContentRootPath = webRoot, WebRootPath = webRoot,
            });
            builder.WebHost.UseTestServer();
            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["SearchEngines:HomeUrl"] = HomeUrl,
                ["SearchEngines:IndexedPaths:0"] = "/",
                ["SearchEngines:IndexedPaths:1"] = "/kontakt",
                ["SearchEngines:DisallowedPaths:0"] = "/admin",
                ["SearchEngines:DisallowedPaths:1"] = "/api/",
                ["SearchEngines:AppPaths:0"] = "/",
                ["SearchEngines:AppPaths:1"] = "/kontakt",
                ["SearchEngines:AppPaths:2"] = "/zamow/*",
                ["SearchEngines:Redirects:/profil"] = "/profil/zamowienia",
            });

            builder.Services.AddSearchEngines(builder.Configuration.GetSection(SearchEngineOptions.SectionName));
            builder.Services.AddAuthentication(NobodyHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, NobodyHandler>(NobodyHandler.SchemeName, null);
            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
            services?.Invoke(builder.Services);

            var app = builder.Build();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapGet("/api/orders", () => "orders");
            app.MapSearchEngineFiles();
            app.MapSpaFallback();
            app.MapMissingFileFallback();
            await app.StartAsync();

            return new TestSite(app, webRoot);
        }
        catch
        {
            Directory.Delete(webRoot, recursive: true);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
        Directory.Delete(_webRoot, recursive: true);
    }

    /// <summary>Signs nobody in, so the fallback policy answers 401 wherever an endpoint does not allow anonymous.</summary>
    private sealed class NobodyHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Nobody";

        public NobodyHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
            => Task.FromResult(AuthenticateResult.NoResult());
    }
}

/// <summary>Answers from a fixed table; any other path is left to AppPaths.</summary>
internal sealed class TablePageHeadResolver : IPageHeadResolver
{
    private readonly IReadOnlyDictionary<string, PageResolution> _pages;

    public TablePageHeadResolver(IReadOnlyDictionary<string, PageResolution> pages)
    {
        _pages = pages;
    }

    public ValueTask<PageResolution> ResolveAsync(HttpContext context, CancellationToken ct)
        => ValueTask.FromResult(_pages.GetValueOrDefault(context.Request.Path.Value ?? "/", PageResolution.NotHandled));
}

internal sealed class ListSitemapSource : ISitemapSource
{
    private readonly SitemapEntry[] _entries;

    public ListSitemapSource(params SitemapEntry[] entries)
    {
        _entries = entries;
    }

    public async IAsyncEnumerable<SitemapEntry> GetEntriesAsync([EnumeratorCancellation] CancellationToken ct)
    {
        foreach (var entry in _entries)
        {
            await Task.Yield();
            yield return entry;
        }
    }
}
