using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

public sealed partial class PredictionFormViewModel(IApiClient api, IRealtimeService realtime, TimeProvider clock, INavigationService navigation) : ViewModelBase
{
    private readonly LockTimer _timer = new(clock);
    private int _groupId;
    private int _predictionId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPrediction), nameof(LoadFailed), nameof(DateText), nameof(CanEdit))]
    private Prediction? _prediction;

    [ObservableProperty]
    private string _goalsLocal = string.Empty;

    [ObservableProperty]
    private string _goalsVisitor = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    private bool _isLocked;

    public bool HasPrediction => Prediction is not null;

    public bool LoadFailed => Prediction is null && HasError;

    public bool CanEdit => HasPrediction && !IsLocked;

    public string? DateText => Prediction?.Match!.LocalDate.ToString("g");

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.PredictionId, out var id) && parameters.TryGetValue(Routes.GroupId, out var groupId))
        {
            _predictionId = (int)id;
            _groupId = (int)groupId;
        }
    }

    public override Task OnAppearingAsync()
    {
        if (Prediction is null)
        {
            return LoadAsync();
        }

        UpdateLock();
        return Task.CompletedTask;
    }

    protected override IDisposable Listen() => realtime.Listen(_groupId, message =>
    {
        if (message.Kind is RealtimeKind.Reconnected || (message.Kind is RealtimeKind.Match && message.Id == Prediction?.MatchId))
        {
            _ = ReloadMatchAsync();
        }
    });

    // Pudo cambiar la hora o cerrarse. Los goles escritos no se tocan.
    private async Task ReloadMatchAsync()
    {
        var result = await api.GetAsync<Prediction>($"api/predictions/{_predictionId}");
        if (result.IsSuccess && HasPrediction)
        {
            Prediction = result.Value;
            UpdateLock();
        }
    }

    public override void OnDisappearing() => _timer.Stop();

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var result = await api.GetAsync<Prediction>($"api/predictions/{_predictionId}");
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            GoalsLocal = result.Value.GoalsLocal?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            GoalsVisitor = result.Value.GoalsVisitor?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            Prediction = result.Value;
            UpdateLock();
        });
        OnPropertyChanged(nameof(LoadFailed));
    }

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (Prediction is not { } prediction)
        {
            return;
        }

        UpdateLock();
        if (IsLocked)
        {
            return;
        }

        if (ReadGoals(GoalsLocal) is not { } local)
        {
            ErrorMessage = Localizer.Get("GoalsLocalError");
            return;
        }

        if (ReadGoals(GoalsVisitor) is not { } visitor)
        {
            ErrorMessage = Localizer.Get("GoalsVisitorError");
            return;
        }

        var result = await api.PutAsync("api/predictions/full", new
        {
            prediction.Id,
            prediction.TournamentId,
            prediction.GroupId,
            prediction.MatchId,
            prediction.UserId,
            GoalsLocal = local,
            GoalsVisitor = visitor
        });

        if (result.IsSuccess)
        {
            await navigation.GoBackAsync();
        }
        else
        {
            ErrorMessage = result.Error.Message;
        }
    });

    private void UpdateLock()
    {
        IsLocked = _timer.IsLocked(Prediction!.Match!);
        _timer.Schedule([Prediction.Match!], UpdateLock);
    }

    private static int? ReadGoals(string text) =>
        int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var goals) ? goals : null;
}
