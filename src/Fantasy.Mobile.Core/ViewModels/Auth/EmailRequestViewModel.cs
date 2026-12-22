using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

/// <summary>Pantallas que solo piden un correo y envían un enlace, que se abre en la web.</summary>
public abstract partial class EmailRequestViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs,
    string url, string titleKey, string hintKey, string sentKey) : ViewModelBase
{
    [ObservableProperty]
    private string _email = string.Empty;

    public string Title => Localizer.Get(titleKey);

    public string Hint => Localizer.Get(hintKey);

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(nameof(Email), out var email))
        {
            Email = (string)email;
        }
    }

    [RelayCommand]
    private Task SendAsync() => RunAsync(async () =>
    {
        ErrorMessage = InputRules.Email(Email);
        if (HasError)
        {
            return;
        }

        var result = await api.PostAsync(url,
            new { Email = Email.Trim(), Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Kind == ApiErrorKind.NotFound ? Localizer.Get("EmailNotRegistered") : result.Error.Message;
            return;
        }

        await dialogs.AlertAsync(Title, Localizer.Get(sentKey));
        await navigation.GoBackAsync();
    });
}

public sealed class RecoverPasswordViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs)
    : EmailRequestViewModel(api, navigation, dialogs, "api/accounts/RecoverPassword",
        "PasswordRecovery", "RecoverPasswordHint", "RecoverPasswordSent");

public sealed class ResendConfirmationViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs)
    : EmailRequestViewModel(api, navigation, dialogs, "api/accounts/ResendToken",
        "ConfirmEmail", "ResendConfirmationHint", "ResendConfirmationSent");
