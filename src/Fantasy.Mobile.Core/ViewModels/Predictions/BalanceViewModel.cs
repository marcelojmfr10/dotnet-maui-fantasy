using CommunityToolkit.Mvvm.ComponentModel;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

/// <summary>Pronósticos de una persona en los partidos con resultado.</summary>
public sealed partial class BalanceViewModel(IApiClient api, IRealtimeService realtime) : PagedListViewModel<Prediction, BalanceItem>(api)
{
    private int _groupId;

    [ObservableProperty]
    private User? _user;

    protected override string Url =>
        $"api/predictions/paginatedBalance?id={_groupId}&email={Uri.EscapeDataString(User?.Email ?? string.Empty)}";

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.GroupId, out var id) && parameters.TryGetValue(Routes.User, out var user))
        {
            _groupId = (int)id;
            User = (User)user;
        }
    }

    protected override IDisposable Listen() => realtime.Listen(_groupId, message =>
    {
        if (message.Kind is RealtimeKind.Match or RealtimeKind.Reconnected)
        {
            _ = ReloadAsync();
        }
    });

    protected override BalanceItem ToItem(Prediction model, IReadOnlyList<BalanceItem> previous) => new(model);
}

public sealed class BalanceItem(Prediction prediction)
{
    public Prediction Prediction { get; } = prediction;

    public string DateText => Prediction.Match!.LocalDate.ToString("g");

    public string RealScoreText => Score.Text(Prediction.Match!.GoalsLocal, Prediction.Match.GoalsVisitor);

    public string PredictedText => $"{Localizer.Get("PredictedScore")}: {Score.Text(Prediction.GoalsLocal, Prediction.GoalsVisitor)}";

    public string PointsText => Score.Points(Prediction.Points);
}
