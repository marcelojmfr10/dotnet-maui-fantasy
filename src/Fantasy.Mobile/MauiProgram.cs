using Fantasy.Mobile.Core.Api;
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
        builder.Services.AddSingleton(ApiSettings.Emulator);
#else
        builder.Services.AddSingleton(ApiSettings.Production);
#endif

        return builder.Build();
    }
}
