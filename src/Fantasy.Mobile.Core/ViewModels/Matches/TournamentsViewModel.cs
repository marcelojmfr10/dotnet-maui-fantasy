using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;

namespace Fantasy.Mobile.Core.ViewModels.Matches;

/// <summary>Torneos activos. Solo para administradores.</summary>
public sealed partial class TournamentsViewModel(IApiClient api, INavigationService navigation) : ViewModelBase
{
    [ObservableProperty]
    private IReadOnlyList<Tournament> _tournaments = [];

    [ObservableProperty]
    private bool _isEmpty;

    /// <summary>Lo controla el gesto de deslizar para actualizar.</summary>
    [ObservableProperty]
    private bool _isRefreshing;

    public override Task OnAppearingAsync() => LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var result = await api.GetAsync<List<Tournament>>("api/tournaments/combo");
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Tournaments = result.Value;
            IsEmpty = Tournaments.Count == 0;
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private Task OpenAsync(Tournament tournament) =>
        navigation.GoToAsync(Routes.TournamentMatches, new Dictionary<string, object> { [Routes.Tournament] = tournament });
}
