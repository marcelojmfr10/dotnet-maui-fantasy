using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

public sealed partial class ChangePasswordViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs) : ViewModelBase
{
    // Texto fijo de Identity: el API lo envía en inglés y sin código.
    private const string WrongPassword = "Incorrect password.";

    [ObservableProperty]
    private string _currentPassword = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    [ObservableProperty]
    private string _passwordConfirm = string.Empty;

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        ErrorMessage = InputRules.Required(CurrentPassword, "CurrentPassword") ??
            InputRules.NewPassword(NewPassword, PasswordConfirm);
        if (HasError)
        {
            return;
        }

        var result = await api.PostAsync("api/accounts/changePassword",
            new { CurrentPassword, NewPassword, Confirm = PasswordConfirm });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message == WrongPassword
                ? Localizer.Get("CurrentPasswordIncorrect")
                : result.Error.Message;
            return;
        }

        CurrentPassword = NewPassword = PasswordConfirm = string.Empty;
        await dialogs.AlertAsync(Localizer.Get("ChangePassword"), Localizer.Get("PasswordChangedSuccessfully"));
        await navigation.GoBackAsync();
    });
}
