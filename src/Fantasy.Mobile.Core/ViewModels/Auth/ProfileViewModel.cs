using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

public sealed partial class ProfileViewModel(Session session, INavigationService navigation, IDialogService dialogs) : ViewModelBase
{
    public string FullName => session.User?.FullName ?? string.Empty;

    public string Email => session.User?.Email ?? string.Empty;

    public string? Photo => session.User?.Photo;

    // Al volver de editar, la sesión ya tiene los datos nuevos.
    public override Task OnAppearingAsync()
    {
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(Photo));
        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task EditAsync() => navigation.GoToAsync(Routes.EditProfile);

    [RelayCommand]
    private Task ChangePasswordAsync() => navigation.GoToAsync(Routes.ChangePassword);

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (await dialogs.ConfirmAsync(Localizer.Get("Logout"), Localizer.Get("LogoutConfirm"), Localizer.Get("Logout")))
        {
            session.SignOut();
        }
    }
}
