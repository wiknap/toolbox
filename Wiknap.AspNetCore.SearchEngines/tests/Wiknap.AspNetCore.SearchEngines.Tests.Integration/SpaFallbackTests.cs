using System.Net;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Integration;

/// <summary>
/// Every address without an endpoint or a file of its own gets index.html, so the app can show its page; the
/// status tells search engines whether there is one. A page head resolver, when there is one, decides first
/// and can give the page its own head; AppPaths decide the rest.
/// </summary>
public sealed class SpaFallbackTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/kontakt")]
    [InlineData("/Kontakt/")]
    [InlineData("/zamow/platnosc?status=ok")]
    public async Task Given_AppPath_When_Get_Then_ReturnsTheAppWithOk(string path)
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("index-stub");
    }

    [Theory]
    [InlineData("/nie-ma-takiej-strony")]
    [InlineData("/kontakt/stary")]
    [InlineData("/api/nie-ma")]
    public async Task Given_UnknownPath_When_Get_Then_ReturnsTheAppWithNotFound(string path)
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("text/html");
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("index-stub");
    }

    // Only a page is answered with the app, as MapFallbackToFile does since .NET 7. Any other method is left to
    // the host: a POST that misses its endpoint, by its address or its content type, gets the host's answer
    // (here the fallback policy's 401), not index.html.
    [Theory]
    [InlineData("POST", "/kontakt")]
    [InlineData("PUT", "/nie-ma-takiej-strony")]
    [InlineData("DELETE", "/api/nie-ma")]
    public async Task Given_RequestThatIsNotForAPage_When_Send_Then_LeavesItToTheHost(string method, string path)
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldNotContain("index-stub");
    }

    [Fact]
    public async Task Given_HeadRequestForAnAppPath_When_Send_Then_ReturnsOk()
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/kontakt"),
            TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task When_GetProtectedEndpoint_Then_ReturnsUnauthorized()
    {
        // Arrange
        // The fallback policy is what the anonymous answers above are measured against.
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync("/api/orders", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Given_RedirectedPath_When_Get_Then_RedirectsPermanentlyKeepingTheQuery()
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync("/profil?tab=2", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.MovedPermanently);
        response.Headers.Location.ShouldBe(new Uri("/profil/zamowienia?tab=2", UriKind.Relative));
    }

    [Fact]
    public async Task Given_ResolverFindsThePage_When_Get_Then_ReturnsTheAppWithThePagesHead()
    {
        // Arrange
        await using var site = await StartWithResolverAsync(new Dictionary<string, PageResolution>
        {
            ["/produkt/1/stol"] = PageResolution.Found(new PageHead
            {
                Title = "Stół | Sklep", Description = "Dębowy stół", CanonicalPath = "/produkt/1/stol",
            }),
        });

        // Act
        var response = await site.Client.GetAsync("/produkt/1/stol", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        html.ShouldContain("<title>Stół | Sklep</title>");
        html.ShouldContain("<meta name=\"description\" content=\"Dębowy stół\" />");
        html.ShouldContain("<link rel=\"canonical\" href=\"https://shop.example/produkt/1/stol\" />");
        html.ShouldNotContain("Domyślny opis");
        html.ShouldContain("index-stub");
    }

    [Fact]
    public async Task Given_ResolverMissesThePage_When_Get_Then_ReturnsTheAppWithNotFound()
    {
        // Arrange
        await using var site = await StartWithResolverAsync(new Dictionary<string, PageResolution>
        {
            ["/kontakt"] = PageResolution.Missing,
        });

        // Act
        var response = await site.Client.GetAsync("/kontakt", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var html = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        html.ShouldContain("<title>Sklep</title>");
        html.ShouldContain("index-stub");
    }

    [Fact]
    public async Task Given_ResolverMovesThePage_When_Get_Then_RedirectsPermanentlyKeepingTheQuery()
    {
        // Arrange
        await using var site = await StartWithResolverAsync(new Dictionary<string, PageResolution>
        {
            ["/product/1"] = PageResolution.MovedTo("/produkt/1/stol"),
        });

        // Act
        var response = await site.Client.GetAsync("/product/1?ref=mail", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.MovedPermanently);
        response.Headers.Location.ShouldBe(new Uri("/produkt/1/stol?ref=mail", UriKind.Relative));
    }

    [Theory]
    [InlineData("/kontakt", HttpStatusCode.OK)]
    [InlineData("/nie-ma", HttpStatusCode.NotFound)]
    public async Task Given_ResolverLeavesThePath_When_Get_Then_FollowsAppPaths(string path, HttpStatusCode status)
    {
        // Arrange
        await using var site = await StartWithResolverAsync(new Dictionary<string, PageResolution>());

        // Act
        var response = await site.Client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(status);
    }

    [Fact]
    public async Task Given_ResolverAndIndexWithoutMarkers_When_Start_Then_ThrowsInvalidOperationException()
        => await Should.ThrowAsync<InvalidOperationException>(async () =>
        {
            await using var site = await TestSite.StartAsync(Environments.Production,
                services => services.AddSingleton<IPageHeadResolver>(new TablePageHeadResolver(new Dictionary<string, PageResolution>())),
                index: "<html><head><title>Sklep</title></head><body></body></html>");
        });

    private static Task<TestSite> StartWithResolverAsync(Dictionary<string, PageResolution> pages)
        => TestSite.StartAsync(Environments.Production,
            services => services.AddSingleton<IPageHeadResolver>(new TablePageHeadResolver(pages)));
}
