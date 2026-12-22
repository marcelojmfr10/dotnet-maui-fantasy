using CommunityToolkit.Mvvm.ComponentModel;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

/// <summary>Pronósticos de todo el grupo para un partido ya bloqueado.</summary>
public sealed partial class MatchPredictionsViewModel(IApiClient api, IRealtimeService realtime) : PagedListViewModel<Prediction, UserPrediction>(api)
{
    private int _groupId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoreText))]
    private Match? _match;

    public string ScoreText => Score.Text(Match?.GoalsLocal, Match?.GoalsVisitor);

    protected override string Url => $"api/predictions/paginatedAllPredictions?id={_groupId}&id2={Match?.Id}";

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id) && parameters.TryGetValue(Routes.Match, out var match))
        {
            _groupId = (int)id;
            Match = (Match)match;
        }
    }

    protected override IDisposable Listen() => realtime.Listen(_groupId, message =>
    {
        if (message.Kind is RealtimeKind.Reconnected || (message.Kind is RealtimeKind.Match && message.Id == Match?.Id))
        {
            _ = ReloadMatchAsync();
        }
    });

    private async Task ReloadMatchAsync()
    {
        var result = await Api.GetAsync<Match>($"api/matches/{Match!.Id}");
        if (result.IsSuccess)
        {
            Match = result.Value;
        }

        await ReloadAsync();
    }

    protected override UserPrediction ToItem(Prediction model, IReadOnlyList<UserPrediction> previous) => new(model);
}

public sealed class UserPrediction(Prediction prediction)
{
    public Prediction Prediction { get; } = prediction;

    public string ScoreText => Score.Text(Prediction.GoalsLocal, Prediction.GoalsVisitor);

    public string PointsText => Score.Points(Prediction.Points);
}
