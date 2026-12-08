using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Unit;

public sealed class AppPathsTests
{
    private static readonly string[] Entries = ["/", "/kontakt", "/zamow/*"];

    private static readonly Dictionary<string, string> Redirects = new()
    {
        ["/profil"] = "/profil/zamowienia",
        ["/stare/*"] = "/",
    };

    [Theory]
    [InlineData("/")]
    [InlineData("/kontakt")]
    [InlineData("/Kontakt")]
    [InlineData("/kontakt/")]
    [InlineData("/zamow")]
    [InlineData("/zamow/kontakt")]
    [InlineData("/zamow/kontakt/platnosc")]
    public void Given_PathAnEntryCovers_When_IsAppPath_Then_ReturnsTrue(string path)
        => AppPaths.IsAppPath(Entries, path).ShouldBeTrue();

    [Theory]
    [InlineData("/kontakty")]
    [InlineData("/kontakt/x")]
    [InlineData("/zamowienie")]
    [InlineData("/nie-ma")]
    public void Given_PathNoEntryCovers_When_IsAppPath_Then_ReturnsFalse(string path)
        => AppPaths.IsAppPath(Entries, path).ShouldBeFalse();

    [Theory]
    [InlineData("/profil", "/profil/zamowienia")]
    [InlineData("/Profil/", "/profil/zamowienia")]
    [InlineData("/stare", "/")]
    [InlineData("/stare/strona", "/")]
    public void Given_RedirectedPath_When_RedirectTarget_Then_ReturnsTheTarget(string path, string target)
        => AppPaths.RedirectTarget(Redirects, path).ShouldBe(target);

    [Theory]
    [InlineData("/profil/zamowienia")]
    [InlineData("/kontakt")]
    public void Given_TargetOrOtherPath_When_RedirectTarget_Then_ReturnsNull(string path)
        => AppPaths.RedirectTarget(Redirects, path).ShouldBeNull();

    [Theory]
    [InlineData("https://shop.example/", "/kontakt", "https://shop.example/kontakt")]
    [InlineData("https://shop.example", "/kontakt", "https://shop.example/kontakt")]
    [InlineData("https://shop.example/", "/", "https://shop.example/")]
    [InlineData("https://shop.example/", "https://cdn.example/a.jpg", "https://cdn.example/a.jpg")]
    public void Given_HomeUrl_When_ToAbsoluteUrl_Then_JoinsWithOneSlash(string homeUrl, string path, string expected)
        => AppPaths.ToAbsoluteUrl(homeUrl, path).ShouldBe(expected);
}
