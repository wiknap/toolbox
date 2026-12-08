using System.Net;
using System.Xml.Linq;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Integration;

/// <summary>
/// Only production asks to be indexed: every other environment answers robots.txt with <c>Disallow: /</c> and
/// has no sitemap, so a test copy of a site never ends up in search results. Both files are anonymous, which
/// the authorization fallback policy would otherwise answer with 401.
/// </summary>
public sealed class SearchEngineFilesTests
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";

    [Fact]
    public async Task Given_Production_When_GetRobots_Then_ListsTheDisallowedPathsAndTheSitemap()
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync("/robots.txt", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/plain");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBe(
            "User-agent: *\nDisallow: /admin\nDisallow: /api/\n\nSitemap: https://shop.example/sitemap.xml\n");
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Development")]
    public async Task Given_OtherEnvironment_When_GetRobots_Then_DisallowsEverything(string environment)
    {
        // Arrange
        await using var site = await TestSite.StartAsync(environment);

        // Act
        var response = await site.Client.GetAsync("/robots.txt", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .ShouldBe("User-agent: *\nDisallow: /\n");
    }

    [Fact]
    public async Task Given_Production_When_GetSitemap_Then_ListsTheIndexedPathsAndTheSourcesPages()
    {
        // Arrange
        var updated = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        await using var site = await TestSite.StartAsync(Environments.Production, services => services
            .AddSingleton<ISitemapSource>(new ListSitemapSource(
                new SitemapEntry("/produkt/1/stol", updated), new SitemapEntry("/produkt/2/krzeslo"))));

        // Act
        var response = await site.Client.GetAsync("/sitemap.xml", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/xml");
        var sitemap = XDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        sitemap.Descendants(Sitemap + "loc").Select(loc => loc.Value).ShouldBe([
            "https://shop.example/", "https://shop.example/kontakt",
            "https://shop.example/produkt/1/stol", "https://shop.example/produkt/2/krzeslo",
        ]);
        sitemap.Descendants(Sitemap + "lastmod").Select(lastmod => lastmod.Value).ShouldBe(["2026-12-01"]);
    }

    [Fact]
    public async Task Given_OtherEnvironment_When_GetSitemap_Then_ReturnsNotFound()
    {
        // Arrange
        await using var site = await TestSite.StartAsync("Staging");

        // Act
        var response = await site.Client.GetAsync("/sitemap.xml", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
