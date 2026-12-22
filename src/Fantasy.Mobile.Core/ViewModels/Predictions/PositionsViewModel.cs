using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

public sealed partial class PositionsViewModel(IApiClient api, IRealtimeService realtime, INavigationService navigation)
    : PagedListViewModel<Position, PositionItem>(api)
{
    private int _groupId;

    protected override string Url => $"api/predictions/positions?id={_groupId}";

    protected override string EmptyKey => "NoPositions";

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id))
        {
            _groupId = (int)id;
        }
    }

    protected override IDisposable Listen() => realtime.Listen(_groupId, message =>
    {
        if (message.Kind is RealtimeKind.Match or RealtimeKind.Members or RealtimeKind.Reconnected)
        {
            _ = ReloadAsync();
        }
    });

    protected override PositionItem ToItem(Position model, IReadOnlyList<PositionItem> previous)
    {
        // Con búsqueda no se conoce el puesto real. Los empatados comparten puesto.
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            return new PositionItem(model, null);
        }

        var last = previous.LastOrDefault();
        return new PositionItem(model, last?.Position.Points == model.Points ? last.Place : previous.Count + 1);
    }

    [RelayCommand]
    private Task OpenAsync(PositionItem item) => navigation.GoToAsync(Routes.Balance, new Dictionary<string, object>
    {
        [Routes.GroupId] = _groupId,
        [Routes.User] = item.Position.User!
    });
}

public sealed record PositionItem(Position Position, int? Place);
