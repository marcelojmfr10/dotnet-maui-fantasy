using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Auth;

public sealed partial class LoginViewModel(IApiClient api, Session session, INavigationService navigation) : ViewModelBase
{
    private const string EmailNotConfirmed = "ERR008";

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    /// <summary>El correo no está confirmado: se ofrece reenviar el enlace.</summary>
    [ObservableProperty]
    private bool _canResend;

    // Al iniciar sesión, la app cambia de pantalla porque escucha Session.Changed.
    [RelayCommand]
    private Task LoginAsync() => RunAsync(async () =>
    {
        CanResend = false;
        ErrorMessage = InputRules.Email(Email) ?? InputRules.Required(Password, "Password");
        if (HasError)
        {
            return;
        }

        var result = await api.PostAsync<TokenResponse>("api/accounts/Login", new { Email = Email.Trim(), Password });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            CanResend = result.Error.Code == EmailNotConfirmed;
            return;
        }

        if (!await session.SignInAsync(result.Value.Token))
        {
            ErrorMessage = ApiErrorReader.Unexpected().Message;
            return;
        }

        Password = string.Empty;
    });

    [RelayCommand]
    private Task RegisterAsync() => navigation.GoToAsync(Routes.Register);

    [RelayCommand]
    private Task RecoverPasswordAsync() => GoWithEmailAsync(Routes.RecoverPassword);

    [RelayCommand]
    private Task ResendConfirmationAsync() => GoWithEmailAsync(Routes.ResendConfirmation);

    private Task GoWithEmailAsync(string route) =>
        navigation.GoToAsync(route, new Dictionary<string, object> { [nameof(EmailRequestViewModel.Email)] = Email.Trim() });
}
