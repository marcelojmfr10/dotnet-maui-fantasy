using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

public sealed partial class PositionsViewModel(IApiClient api, INavigationService navigation)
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

    public override Task OnAppearingAsync() => Items.Count == 0 ? RefreshAsync() : Task.CompletedTask;

    protected override PositionItem ToItem(Position model)
    {
        // Con búsqueda no se conoce el puesto real. Los empatados comparten puesto.
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            return new PositionItem(model, null);
        }

        var previous = Items.LastOrDefault();
        return new PositionItem(model, previous?.Position.Points == model.Points ? previous.Place : Items.Count + 1);
    }

    [RelayCommand]
    private Task OpenAsync(PositionItem item) => navigation.GoToAsync(Routes.Balance, new Dictionary<string, object>
    {
        [Routes.GroupId] = _groupId,
        [Routes.User] = item.Position.User!
    });
}

public sealed record PositionItem(Position Position, int? Place);
