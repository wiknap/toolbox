using System.Net;

using Microsoft.Extensions.Hosting;

using Shouldly;

using Xunit;

namespace Wiknap.AspNetCore.SearchEngines.Tests.Integration;

/// <summary>
/// An address that looks like a file matches no SPA fallback, so without this the authorization fallback policy
/// answers it with 401: every scanner probe and every robots.txt look-alike.
/// </summary>
public sealed class MissingFileFallbackTests
{
    [Theory]
    [InlineData("/wp-login.php")]
    [InlineData("/.env")]
    [InlineData("/images/nie-ma.png")]
    public async Task Given_MissingFile_When_Get_Then_ReturnsNotFound(string path)
    {
        // Arrange
        await using var site = await TestSite.StartAsync(Environments.Production);

        // Act
        var response = await site.Client.GetAsync(path, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
