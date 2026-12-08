using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Wiknap.AspNetCore.SearchEngines;

public static class SearchEngineServiceCollectionExtensions
{
    /// <summary>
    /// Binds <see cref="SearchEngineOptions"/> from <paramref name="section"/> and checks them when the host
    /// starts. Register an <see cref="IPageHeadResolver"/> or an <see cref="ISitemapSource"/> alongside for
    /// pages the configuration cannot list.
    /// </summary>
    public static IServiceCollection AddSearchEngines(this IServiceCollection services, IConfiguration section)
    {
        services.AddOptions<SearchEngineOptions>()
            .Bind(section)
            .Validate(options => Uri.TryCreate(options.HomeUrl, UriKind.Absolute, out _),
                $"{SearchEngineOptions.SectionName}:{nameof(SearchEngineOptions.HomeUrl)} must be an absolute URL.")
            .Validate(options => options.IndexedPaths is not null && options.AppPaths is not null,
                $"{SearchEngineOptions.SectionName} needs {nameof(SearchEngineOptions.IndexedPaths)} and {nameof(SearchEngineOptions.AppPaths)}.")
            .ValidateOnStart();

        return services;
    }
}
