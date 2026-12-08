using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Unit;

public sealed class RobotsBuilderTests
{
    [Fact]
    public void Given_NoRules_When_Build_Then_AllowsEverything()
        => new RobotsBuilder().Build().ShouldBe("User-agent: *\n");

    [Fact]
    public void Given_PathsAndSitemap_When_Build_Then_ListsThemInOrder()
    {
        // Arrange
        var builder = new RobotsBuilder()
            .Disallow("/api/")
            .Disallow(["/admin", "/zamow"])
            .Sitemap("https://shop.example/sitemap.xml");

        // Act
        var robots = builder.Build();

        // Assert
        robots.ShouldBe(
            "User-agent: *\n" +
            "Disallow: /api/\n" +
            "Disallow: /admin\n" +
            "Disallow: /zamow\n" +
            "\n" +
            "Sitemap: https://shop.example/sitemap.xml\n");
    }
}
