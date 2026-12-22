namespace Fantasy.Mobile.Core.Services;

public interface IDialogService
{
    Task AlertAsync(string title, string message);

    /// <returns><c>true</c> si el usuario acepta.</returns>
    Task<bool> ConfirmAsync(string title, string message, string accept);
}
