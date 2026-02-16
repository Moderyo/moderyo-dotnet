using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Moderyo;

/// <summary>
/// Extension methods for configuring Moderyo services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Add Moderyo client to the service collection
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configure">Configuration action</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddModeryo(
        this IServiceCollection services,
        Action<ModeryoOptions> configure)
    {
        services.Configure(configure);
        services.TryAddSingleton<IModeryoClient>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModeryoOptions>>();
            var httpClientFactory = sp.GetService<IHttpClientFactory>();
            var httpClient = httpClientFactory?.CreateClient("Moderyo");
            return new ModeryoClient(options.Value, httpClient);
        });

        return services;
    }

    /// <summary>
    /// Add Moderyo client to the service collection from configuration section
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configuration">Configuration section</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddModeryo(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ModeryoOptions>(configuration);
        services.TryAddSingleton<IModeryoClient>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModeryoOptions>>();
            var httpClientFactory = sp.GetService<IHttpClientFactory>();
            var httpClient = httpClientFactory?.CreateClient("Moderyo");
            return new ModeryoClient(options.Value, httpClient);
        });

        return services;
    }

    /// <summary>
    /// Add Moderyo client with HttpClient factory support
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configure">Configuration action</param>
    /// <param name="configureHttpClient">HttpClient configuration action</param>
    /// <returns>Service collection for chaining</returns>
    public static IServiceCollection AddModeryo(
        this IServiceCollection services,
        Action<ModeryoOptions> configure,
        Action<HttpClient>? configureHttpClient = null)
    {
        services.Configure(configure);

        var httpClientBuilder = services.AddHttpClient("Moderyo");
        
        if (configureHttpClient != null)
        {
            httpClientBuilder.ConfigureHttpClient(configureHttpClient);
        }

        services.TryAddSingleton<IModeryoClient>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<ModeryoOptions>>();
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var httpClient = httpClientFactory.CreateClient("Moderyo");
            
            // Configure base address from options
            httpClient.BaseAddress = new Uri(options.Value.BaseUrl.TrimEnd('/'));
            httpClient.Timeout = options.Value.Timeout;
            
            return new ModeryoClient(options.Value, httpClient);
        });

        return services;
    }
}
