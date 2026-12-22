using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.ViewModels.Auth;
using Fantasy.Mobile.Core.ViewModels.Groups;
using Fantasy.Mobile.Core.ViewModels.Matches;
using Fantasy.Mobile.Core.ViewModels.Predictions;
using Microsoft.Extensions.DependencyInjection;

namespace Fantasy.Mobile.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>Registra Core. La app debe registrar además <see cref="ITokenStore"/> y los servicios de plataforma de <c>Services</c>.</summary>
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

        services.AddSingleton<Func<IHubLink>>(provider => () => ActivatorUtilities.CreateInstance<SignalRLink>(provider));
        services.AddSingleton<IRealtimeService, RealtimeService>();

        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddTransient<RecoverPasswordViewModel>();
        services.AddTransient<ResendConfirmationViewModel>();
        services.AddTransient<ProfileViewModel>();
        services.AddTransient<EditProfileViewModel>();
        services.AddTransient<ChangePasswordViewModel>();
        services.AddTransient<GroupsViewModel>();
        services.AddTransient<GroupDetailsViewModel>();
        services.AddTransient<GroupFormViewModel>();
        services.AddTransient<GroupMembersViewModel>();
        services.AddTransient<JoinGroupViewModel>();
        services.AddTransient<PredictionsViewModel>();
        services.AddTransient<PredictionFormViewModel>();
        services.AddTransient<MatchPredictionsViewModel>();
        services.AddTransient<PositionsViewModel>();
        services.AddTransient<BalanceViewModel>();
        services.AddTransient<TournamentsViewModel>();
        services.AddTransient<TournamentMatchesViewModel>();
        services.AddTransient<CloseMatchViewModel>();

        return services;
    }
}
