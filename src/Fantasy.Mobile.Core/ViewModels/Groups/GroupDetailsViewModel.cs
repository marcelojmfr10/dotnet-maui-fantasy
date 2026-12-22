using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

public sealed partial class GroupDetailsViewModel(IApiClient api, IRealtimeService realtime, Session session, ApiSettings settings,
    INavigationService navigation, IShareService share) : ViewModelBase
{
    private int _groupId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGroup), nameof(CanManage), nameof(CanManageMembers), nameof(CanShare), nameof(IsInactive))]
    private Group? _group;

    public bool HasGroup => Group is not null;

    /// <summary>Administrador del grupo o del sistema, igual que en el API.</summary>
    public bool CanManage => Group is not null && session.User is { } user &&
        (user.IsAdmin || string.Equals(Group.Admin?.Email, user.Email, StringComparison.OrdinalIgnoreCase));

    public bool CanManageMembers => CanManage && Group!.IsActive;

    public bool CanShare => Group is { IsActive: true };

    public bool IsInactive => Group is { IsActive: false };

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id))
        {
            _groupId = (int)id;
        }
    }

    protected override IDisposable Listen() => realtime.Listen(_groupId, message =>
    {
        if (message.Kind is RealtimeKind.Members or RealtimeKind.Reconnected)
        {
            _ = LoadAsync();
        }
    });

    // Se recarga siempre: al volver de editar o de miembros los datos pueden haber cambiado.
    public override Task OnAppearingAsync() => LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        var result = await api.GetAsync<Group>($"api/groups/{_groupId}");
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        Group = result.Value;
    });

    [RelayCommand]
    private Task ShareAsync() => Group is null
        ? Task.CompletedTask
        : share.ShareTextAsync(Localizer.Get("ShareInvitation"), GroupInvitation.Text(Group, settings));

    [RelayCommand]
    private Task EditAsync() => GoToAsync(Routes.GroupForm);

    [RelayCommand]
    private Task MembersAsync() => GoToAsync(Routes.GroupMembers);

    [RelayCommand]
    private Task PredictionsAsync() => GoToAsync(Routes.Predictions);

    [RelayCommand]
    private Task PositionsAsync() => GoToAsync(Routes.Positions);

    private Task GoToAsync(string route) =>
        navigation.GoToAsync(route, new Dictionary<string, object> { [Routes.GroupId] = _groupId });
}
