using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Predictions;

namespace Fantasy.Mobile.Core.ViewModels.Matches;

/// <summary>Carga el resultado de un partido. El API lo cierra y asigna los puntos.</summary>
public sealed partial class CloseMatchViewModel(IApiClient api, TimeProvider clock, INavigationService navigation,
    IDialogService dialogs) : ViewModelBase
{
    private int _matchId;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMatch), nameof(CanClose), nameof(IsClosed), nameof(DateText))]
    private Match? _match;

    [ObservableProperty]
    private string _goalsLocal = string.Empty;

    [ObservableProperty]
    private string _goalsVisitor = string.Empty;

    /// <summary>Falló la carga inicial: solo se puede reintentar.</summary>
    [ObservableProperty]
    private bool _loadFailed;

    public bool HasMatch => Match is not null;

    public bool IsClosed => Match is { HasResult: true };

    public bool CanClose => Match is { HasResult: false };

    public string? DateText => Match?.LocalDate.ToString("g");

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.MatchId, out var id))
        {
            _matchId = (int)id;
        }
    }

    public override Task OnAppearingAsync() => HasMatch ? Task.CompletedTask : LoadAsync();

    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        await ReadMatchAsync();
        LoadFailed = !HasMatch;
    });

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async () =>
    {
        if (!CanClose)
        {
            return;
        }

        if (Score.Read(GoalsLocal) is not { } local)
        {
            ErrorMessage = Localizer.Get("GoalsLocalError");
            return;
        }

        if (Score.Read(GoalsVisitor) is not { } visitor)
        {
            ErrorMessage = Localizer.Get("GoalsVisitorError");
            return;
        }

        if (!await ConfirmAsync(Match!, local, visitor))
        {
            return;
        }

        // El API reemplaza el partido completo: se parte de los datos actuales para no pisar
        // un resultado o un cambio de fecha hecho mientras tanto por otra persona.
        if (!await ReadMatchAsync() || !CanClose)
        {
            return;
        }

        var match = Match!;
        var result = await api.PutAsync("api/matches/full", new
        {
            match.Id,
            match.TournamentId,
            match.Date,
            match.IsActive,
            match.LocalId,
            match.VisitorId,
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

    private Task<bool> ConfirmAsync(Match match, int local, int visitor)
    {
        var message = Localizer.Format("CloseMatchConfirm", match.Local?.Name ?? "", Score.Text(local, visitor), match.Visitor?.Name ?? "");
        if (match.Date > clock.GetUtcNow().UtcDateTime)
        {
            message = $"{Localizer.Get("MatchNotStarted")}\n\n{message}";
        }

        return dialogs.ConfirmAsync(Localizer.Get("CloseMatch"), message, Localizer.Get("CloseMatch"));
    }

    private async Task<bool> ReadMatchAsync()
    {
        var result = await api.GetAsync<Match>($"api/matches/{_matchId}");
        if (result.IsSuccess)
        {
            Match = result.Value;
            if (IsClosed)
            {
                GoalsLocal = Match.GoalsLocal?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
                GoalsVisitor = Match.GoalsVisitor?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
            }
        }
        else
        {
            ErrorMessage = result.Error.Message;
        }

        return result.IsSuccess;
    }
}
