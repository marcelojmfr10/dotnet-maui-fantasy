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
    public const string GroupDetails = "group";
    public const string GroupForm = "group-form";
    public const string GroupMembers = "group-members";
    public const string JoinGroup = "join-group";

    /// <summary>Parámetro con el Id del grupo, para las páginas de grupos.</summary>
    public const string GroupId = "groupId";
}
