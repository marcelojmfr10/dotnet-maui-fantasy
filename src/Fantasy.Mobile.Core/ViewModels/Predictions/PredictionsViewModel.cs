using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

/// <summary>Mis pronósticos en un grupo.</summary>
public sealed partial class PredictionsViewModel(IApiClient api, Session session, TimeProvider clock,
    INavigationService navigation, IDialogService dialogs) : PagedListViewModel<Prediction, PredictionItem>(api)
{
    private readonly LockTimer _timer = new(clock);
    private int _groupId;
    private bool _isActiveMember;
    private PredictionItem? _opened;

    protected override string Url => $"api/predictions/paginated?id={_groupId}";

    protected override string EmptyKey => "NoPredictions";

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id))
        {
            _groupId = (int)id;
        }
    }

    public override async Task OnAppearingAsync()
    {
        if (Items.Count == 0)
        {
            await RefreshAsync();
            return;
        }

        // Al volver de editar se actualiza solo ese pronóstico, para no perder la posición en la lista.
        UpdateLocks();
        if (_opened is { } opened)
        {
            _opened = null;
            var result = await Api.GetAsync<Prediction>($"api/predictions/{opened.Prediction.Id}");
            if (result.IsSuccess)
            {
                opened.Prediction = result.Value;
                UpdateLocks();
            }
        }
    }

    public override void OnDisappearing() => _timer.Stop();

    protected override async Task BeforeRefreshAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(Filter))
        {
            return;
        }

        // El API crea aquí los pronósticos vacíos de los partidos nuevos. Si falla, la lista informará del error.
        await Api.GetAsync($"api/groups/CheckPredictionsForAllMatches/{_groupId}", cancellationToken);

        var email = Uri.EscapeDataString(session.User?.Email ?? string.Empty);
        var member = await Api.GetAsync<UserGroup>($"api/userGroups/{_groupId}/{email}", cancellationToken);
        _isActiveMember = member.Value?.IsActive ?? false;
    }

    protected override PredictionItem ToItem(Prediction model) => new(model, _timer.IsLocked(model.Match!), OpenAsync);

    protected override void OnItemsChanged() => _timer.Schedule(Items.Select(x => x.Prediction.Match!), UpdateLocks);

    private void UpdateLocks()
    {
        foreach (var item in Items)
        {
            item.IsLocked = _timer.IsLocked(item.Prediction.Match!);
        }

        OnItemsChanged();
    }

    private async Task OpenAsync(PredictionItem item)
    {
        if (_timer.IsLocked(item.Prediction.Match!))
        {
            await navigation.GoToAsync(Routes.MatchPredictions, new Dictionary<string, object>
            {
                [Routes.GroupId] = _groupId,
                [Routes.Match] = item.Prediction.Match!
            });
        }
        else if (_isActiveMember)
        {
            _opened = item;
            await navigation.GoToAsync(Routes.PredictionForm, new Dictionary<string, object> { [Routes.PredictionId] = item.Prediction.Id });
        }
        else
        {
            await dialogs.AlertAsync(Localizer.Get("Prediction"), Localizer.Get("ERR019"));
        }
    }
}

public sealed partial class PredictionItem(Prediction prediction, bool isLocked, Func<PredictionItem, Task> open) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoreText), nameof(PointsText), nameof(DateText), nameof(RealScoreText), nameof(HasRealScore))]
    private Prediction _prediction = prediction;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionText))]
    private bool _isLocked = isLocked;

    public string DateText => Prediction.Match!.LocalDate.ToString("g");

    public string ScoreText => Score.Text(Prediction.GoalsLocal, Prediction.GoalsVisitor);

    public bool HasRealScore => Prediction.Match!.GoalsLocal is not null;

    public string RealScoreText => $"{Localizer.Get("RealScore")}: {Score.Text(Prediction.Match!.GoalsLocal, Prediction.Match.GoalsVisitor)}";

    public string PointsText => Score.Points(Prediction.Points);

    public string ActionText => Localizer.Get(IsLocked ? "WatchPredictions" : "Edit");

    [RelayCommand]
    private Task OpenAsync() => open(this);
}
