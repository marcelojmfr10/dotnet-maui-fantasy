using Fantasy.Mobile.Core;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Pages.Auth;
using Fantasy.Mobile.Pages.Groups;
using Fantasy.Mobile.Pages.Matches;
using Fantasy.Mobile.Pages.Predictions;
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
        builder.Services.AddSingleton(Share.Default);
        builder.Services.AddSingleton<IShareService, ShareService>();
        builder.Services.AddSingleton(MediaPicker.Default);
        builder.Services.AddSingleton<IPhotoPicker, PhotoPicker>();

        // Pestañas y login: las crea el Shell.
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<GroupsPage>();
        builder.Services.AddTransient<TournamentsPage>();
        builder.Services.AddTransient<ProfilePage>();

        AddPage<RegisterPage>(Routes.Register);
        AddPage<RecoverPasswordPage>(Routes.RecoverPassword);
        AddPage<ResendConfirmationPage>(Routes.ResendConfirmation);
        AddPage<EditProfilePage>(Routes.EditProfile);
        AddPage<ChangePasswordPage>(Routes.ChangePassword);
        AddPage<GroupDetailsPage>(Routes.GroupDetails);
        AddPage<GroupFormPage>(Routes.GroupForm);
        AddPage<GroupMembersPage>(Routes.GroupMembers);
        AddPage<JoinGroupPage>(Routes.JoinGroup);
        AddPage<PredictionsPage>(Routes.Predictions);
        AddPage<PredictionFormPage>(Routes.PredictionForm);
        AddPage<MatchPredictionsPage>(Routes.MatchPredictions);
        AddPage<PositionsPage>(Routes.Positions);
        AddPage<BalancePage>(Routes.Balance);
        AddPage<TournamentMatchesPage>(Routes.TournamentMatches);
        AddPage<CloseMatchPage>(Routes.CloseMatch);

        return builder.Build();

        void AddPage<TPage>(string route) where TPage : Page
        {
            builder.Services.AddTransient<TPage>();
            Routing.RegisterRoute(route, typeof(TPage));
        }
    }
}
