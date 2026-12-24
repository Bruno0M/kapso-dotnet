using KapsoDotnet;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers <see cref="KapsoClient"/> on an <see cref="IServiceCollection"/>.
/// </summary>
public static class KapsoServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="KapsoClient"/> as a typed client over <c>IHttpClientFactory</c>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configures the client options. <c>ApiKey</c> is required.</param>
    /// <returns>
    /// The <see cref="IHttpClientBuilder"/> for the underlying client, so the host can compose
    /// resilience — <c>AddStandardResilienceHandler()</c>, custom handlers, timeouts. The SDK
    /// deliberately ships none of that itself.
    /// </returns>
    public static IHttpClientBuilder AddKapsoClient(
        this IServiceCollection services,
        Action<KapsoClientOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.AddSingleton(_ =>
        {
            var options = new KapsoClientOptions { ApiKey = string.Empty };
            configure(options);
            options.Validate();
            return options;
        });

        // The factory overload only exists on the two-parameter AddHttpClient<TClient, TImplementation>;
        // the one-parameter form has no Func overload and would bind to Action<IServiceProvider, HttpClient>.
        return services.AddHttpClient<KapsoClient, KapsoClient>(static (httpClient, serviceProvider) =>
            new KapsoClient(httpClient, serviceProvider.GetRequiredService<KapsoClientOptions>()));
    }
}
