using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Services;

public sealed class DialogService : IDialogService
{
    public Task AlertAsync(string title, string message) =>
        Page.DisplayAlert(title, message, Localizer.Get("Ok"));

    public Task<bool> ConfirmAsync(string title, string message, string accept) =>
        Page.DisplayAlert(title, message, accept, Localizer.Get("Cancel"));

    private static Page Page => Application.Current!.Windows[0].Page!;
}
