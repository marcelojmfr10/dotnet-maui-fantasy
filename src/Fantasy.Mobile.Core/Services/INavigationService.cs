namespace Fantasy.Mobile.Core.Services;

public interface INavigationService
{
    Task GoToAsync(string route, IDictionary<string, object>? parameters = null);

    Task GoBackAsync();
}

public static class Routes
{
    public const string Register = "register";
    public const string RecoverPassword = "recover-password";
    public const string ResendConfirmation = "resend-confirmation";
}
