using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

public sealed partial class ProfileViewModel(Session session, IDialogService dialogs) : ViewModelBase
{
    public string FullName => session.User?.FullName ?? string.Empty;

    public string Email => session.User?.Email ?? string.Empty;

    [RelayCommand]
    private async Task LogoutAsync()
    {
        if (await dialogs.ConfirmAsync(Localizer.Get("Logout"), Localizer.Get("LogoutConfirm"), Localizer.Get("Logout")))
        {
            session.SignOut();
        }
    }
}
