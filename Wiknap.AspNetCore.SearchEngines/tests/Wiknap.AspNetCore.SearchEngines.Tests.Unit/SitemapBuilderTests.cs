using System.Xml.Linq;

using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Unit;

public sealed class SitemapBuilderTests
{
    private static readonly XNamespace Namespace = "http://www.sitemaps.org/schemas/sitemap/0.9";

    [Fact]
    public void Given_Urls_When_Build_Then_ListsEachAsALocInOrder()
    {
        // Arrange
        var builder = new SitemapBuilder()
            .AddUrl("https://shop.example/")
            .AddUrls(["https://shop.example/cennik", "https://shop.example/kontakt?a=1&b=2"]);

        // Act
        var xml = builder.Build();

        // Assert
        xml.ShouldStartWith("<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n");
        var sitemap = XDocument.Parse(xml);
        sitemap.Root.ShouldNotBeNull().Name.ShouldBe(Namespace + "urlset");
        sitemap.Descendants(Namespace + "loc").Select(loc => loc.Value).ShouldBe(
            ["https://shop.example/", "https://shop.example/cennik", "https://shop.example/kontakt?a=1&b=2"]);
    }

    [Fact]
    public void Given_LastModified_When_Build_Then_WritesItAsAUtcDate()
    {
        // Arrange
        var builder = new SitemapBuilder()
            .AddUrl("https://shop.example/produkt/1/stol", new DateTimeOffset(2026, 12, 8, 23, 30, 0, TimeSpan.FromHours(-2)))
            .AddUrl("https://shop.example/");

        // Act
        var sitemap = XDocument.Parse(builder.Build());

        // Assert
        var urls = sitemap.Descendants(Namespace + "url").ToArray();
        urls[0].Element(Namespace + "lastmod").ShouldNotBeNull().Value.ShouldBe("2026-12-09");
        urls[1].Element(Namespace + "lastmod").ShouldBeNull();
    }

    [Fact]
    public void Given_NoUrls_When_Build_Then_ReturnsAnEmptyUrlSet()
    {
        // Act
        var sitemap = XDocument.Parse(new SitemapBuilder().Build());

        // Assert
        sitemap.Root.ShouldNotBeNull().Elements().ShouldBeEmpty();
    }
}
