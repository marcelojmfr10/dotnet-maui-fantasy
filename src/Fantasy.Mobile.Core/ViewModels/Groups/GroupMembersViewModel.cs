using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

public sealed class GroupMembersViewModel(IApiClient api, IRealtimeService realtime) : PagedListViewModel<UserGroup, GroupMember>(api)
{
    private int _groupId;

    protected override string Url => $"api/userGroups/paginated?id={_groupId}";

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
            _ = ReloadAsync();
        }
    });

    protected override GroupMember ToItem(UserGroup model, IReadOnlyList<GroupMember> previous) => new(model, ToggleAsync);

    private async Task ToggleAsync(GroupMember member)
    {
        ErrorMessage = null;
        var result = await Api.PutAsync("api/userGroups/full", new
        {
            member.Membership.Id,
            member.Membership.UserId,
            GroupId = _groupId,
            IsActive = !member.IsActive
        });

        if (result.IsSuccess)
        {
            member.IsActive = !member.IsActive;
        }
        else
        {
            ErrorMessage = result.Error.Message;
        }
    }
}

public sealed partial class GroupMember(UserGroup membership, Func<GroupMember, Task> toggle) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(ActionText))]
    private bool _isActive = membership.IsActive;

    public UserGroup Membership { get; } = membership;

    public string StatusText => Localizer.Get(IsActive ? "Active" : "Inactive");

    public string ActionText => Localizer.Get(IsActive ? "Deactivate" : "Activate");

    [RelayCommand]
    private Task ToggleAsync() => toggle(this);
}
