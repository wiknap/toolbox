using System.Text.Json.Nodes;

using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Unit;

public sealed class PageTemplateTests
{
    private const string HomeUrl = "https://shop.example/";

    private const string Index = """
        <!DOCTYPE html>
        <html lang="pl">
        <head>
            <meta charset="utf-8" />
            <title>Sklep</title>
            <!--head:start-->
            <meta name="description" content="Domyślny opis" />
            <!--head:end-->
            <link href="css/app.css" rel="stylesheet" />
        </head>
        <body><div id="app"></div></body>
        </html>
        """;

    [Fact]
    public void Given_Head_When_Render_Then_ReplacesTheTitleAndTheMarkedPart()
    {
        // Arrange
        var template = PageTemplate.Parse(Index);
        var head = new PageHead
        {
            Title = "Biurko Amber | Sklep",
            Description = "Dębowe biurko",
            CanonicalPath = "/produkt/1/biurko-amber",
            ImageUrl = "https://cdn.example/amber.jpg",
            OpenGraphType = "product",
        };

        // Act
        var html = template.Render(head, HomeUrl);

        // Assert
        html.ShouldContain("<title>Biurko Amber | Sklep</title>");
        html.ShouldNotContain("Domyślny opis");
        html.ShouldContain("<meta name=\"description\" content=\"Dębowe biurko\" />");
        html.ShouldContain("<link rel=\"canonical\" href=\"https://shop.example/produkt/1/biurko-amber\" />");
        html.ShouldContain("<meta property=\"og:type\" content=\"product\" />");
        html.ShouldContain("<meta property=\"og:title\" content=\"Biurko Amber | Sklep\" />");
        html.ShouldContain("<meta property=\"og:description\" content=\"Dębowe biurko\" />");
        html.ShouldContain("<meta property=\"og:url\" content=\"https://shop.example/produkt/1/biurko-amber\" />");
        html.ShouldContain("<meta property=\"og:image\" content=\"https://cdn.example/amber.jpg\" />");
        html.ShouldContain("<link href=\"css/app.css\" rel=\"stylesheet\" />");
        html.ShouldContain("<!--head:start-->");
        html.ShouldContain("<!--head:end-->");
    }

    [Fact]
    public void Given_ValuesWithMarkup_When_Render_Then_EncodesThem()
    {
        // Arrange
        var template = PageTemplate.Parse(Index);
        var head = new PageHead
        {
            Title = "</title><script>alert(1)</script>",
            Description = "\" onload=\"alert(1)",
            CanonicalPath = "/a?b=1&c=2",
        };

        // Act
        var html = template.Render(head, HomeUrl);

        // Assert
        html.ShouldNotContain("<script>alert(1)</script>");
        html.ShouldNotContain("\" onload=\"");
        html.ShouldContain("<title>&lt;/title&gt;&lt;script&gt;alert(1)&lt;/script&gt;</title>");
        html.ShouldContain("href=\"https://shop.example/a?b=1&amp;c=2\"");
    }

    [Fact]
    public void Given_StructuredData_When_Render_Then_WritesItAsJsonLdThatCannotCloseTheScript()
    {
        // Arrange
        var template = PageTemplate.Parse(Index);
        var product = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "Product",
            ["name"] = "Stół </script><script>alert(1)</script>",
        };
        var head = new PageHead { Title = "Stół", StructuredData = [product] };

        // Act
        var html = template.Render(head, HomeUrl);

        // Assert
        html.ShouldContain("<script type=\"application/ld+json\">{\"@context\":\"https://schema.org\",\"@type\":\"Product\",");
        html.ShouldContain("Stół");
        html.ShouldNotContain("</script><script>alert(1)");
        var json = html[(html.IndexOf("application/ld+json\">", StringComparison.Ordinal) + 21)..];
        JsonNode.Parse(json[..json.IndexOf("</script>", StringComparison.Ordinal)]).ShouldNotBeNull()["name"]
            .ShouldNotBeNull().GetValue<string>().ShouldBe("Stół </script><script>alert(1)</script>");
    }

    [Fact]
    public void Given_OnlyATitle_When_Render_Then_WritesNoEmptyTags()
    {
        // Arrange
        var template = PageTemplate.Parse(Index);

        // Act
        var html = template.Render(new PageHead { Title = "Sklep" }, HomeUrl);

        // Assert
        html.ShouldNotContain("name=\"description\"");
        html.ShouldNotContain("rel=\"canonical\"");
        html.ShouldNotContain("og:image");
        html.ShouldNotContain("application/ld+json");
        html.ShouldContain("<meta property=\"og:title\" content=\"Sklep\" />");
    }

    [Theory]
    [InlineData("<html><head><!--head:start--><!--head:end--></head></html>")]
    [InlineData("<html><head><title>Sklep</title><!--head:end--></head></html>")]
    [InlineData("<html><head><title>Sklep</title><!--head:start--></head></html>")]
    [InlineData("<html><head><title>Sklep</title><!--head:end--><!--head:start--></head></html>")]
    public void Given_IndexWithoutTitleOrMarkers_When_Parse_Then_ThrowsInvalidOperationException(string index)
        => Should.Throw<InvalidOperationException>(() => PageTemplate.Parse(index));
}
