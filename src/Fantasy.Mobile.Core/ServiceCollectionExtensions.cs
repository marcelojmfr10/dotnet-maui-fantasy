using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Fantasy.Mobile.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>Registra Core. La app debe registrar además <see cref="ITokenStore"/>.</summary>
    public static IServiceCollection AddFantasyCore(this IServiceCollection services, ApiSettings settings)
    {
        services.AddSingleton(settings);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<Session>();
        services.AddTransient<AuthHeaderHandler>();
        services.AddHttpClient<IApiClient, ApiClient>(client =>
            {
                client.BaseAddress = settings.BaseUrl;
                // Azure tarda en responder la primera petición si la app estaba dormida.
                client.Timeout = TimeSpan.FromSeconds(60);
            })
            .AddHttpMessageHandler<AuthHeaderHandler>();

        return services;
    }
}
