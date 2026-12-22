using Fantasy.Mobile.Core;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Pages.Auth;
using Fantasy.Mobile.Services;
using Microsoft.Extensions.Logging;

namespace Fantasy.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
        builder.Services.AddFantasyCore(ApiSettings.Emulator);
#else
        builder.Services.AddFantasyCore(ApiSettings.Production);
#endif

        builder.Services.AddSingleton(SecureStorage.Default);
        builder.Services.AddSingleton<ITokenStore, SecureTokenStore>();
        builder.Services.AddSingleton<INavigationService, ShellNavigationService>();
        builder.Services.AddSingleton<IDialogService, DialogService>();

        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<ProfilePage>();
        builder.Services.AddTransient<RegisterPage>();
        builder.Services.AddTransient<RecoverPasswordPage>();
        builder.Services.AddTransient<ResendConfirmationPage>();
        Routing.RegisterRoute(Routes.Register, typeof(RegisterPage));
        Routing.RegisterRoute(Routes.RecoverPassword, typeof(RecoverPasswordPage));
        Routing.RegisterRoute(Routes.ResendConfirmation, typeof(ResendConfirmationPage));

        return builder.Build();
    }
}
