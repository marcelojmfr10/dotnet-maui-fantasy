using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

public sealed partial class GroupsViewModel(IApiClient api, IRealtimeService realtime, INavigationService navigation)
    : PagedListViewModel<Group, Group>(api)
{
    protected override string Url => "api/groups/paginated";

    protected override string EmptyKey => "NoGroups";

    protected override Group ToItem(Group model, IReadOnlyList<Group> previous) => model;

    protected override IDisposable Listen() => realtime.Listen(null, message =>
    {
        if (message.Kind is RealtimeKind.Groups or RealtimeKind.Reconnected)
        {
            _ = ReloadAsync();
        }
    });

    [RelayCommand]
    private Task OpenAsync(Group group) => navigation.GoToAsync(Routes.GroupDetails,
        new Dictionary<string, object> { [Routes.GroupId] = group.Id });

    [RelayCommand]
    private Task CreateAsync() => navigation.GoToAsync(Routes.GroupForm);

    [RelayCommand]
    private Task JoinAsync() => navigation.GoToAsync(Routes.JoinGroup);
}
