using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

public sealed partial class JoinGroupViewModel(IApiClient api, INavigationService navigation, IDialogService dialogs) : ViewModelBase
{
    private const string AlreadyExists = "ERR003";

    [ObservableProperty]
    private string _code = string.Empty;

    [RelayCommand]
    private Task JoinAsync() => RunAsync(async () =>
    {
        var code = GroupInvitation.ReadCode(Code);
        if (code is null)
        {
            ErrorMessage = Localizer.Get("InvalidGroupCode");
            return;
        }

        var result = await api.PostAsync("api/userGroups/join", new { Code = code });
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Code == AlreadyExists ? Localizer.Get("AlreadyInGroup") : result.Error.Message;
            return;
        }

        await dialogs.AlertAsync(Localizer.Get("JoinGroup"), Localizer.Get("JoinedGroup"));
        await navigation.GoBackAsync();
    });
}
