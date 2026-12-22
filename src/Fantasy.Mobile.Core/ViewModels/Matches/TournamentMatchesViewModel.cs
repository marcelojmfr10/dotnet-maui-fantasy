using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Predictions;

namespace Fantasy.Mobile.Core.ViewModels.Matches;

public sealed partial class TournamentMatchesViewModel(IApiClient api, INavigationService navigation)
    : PagedListViewModel<Match, MatchItem>(api)
{
    [ObservableProperty]
    private Tournament? _tournament;

    protected override string Url => $"api/matches/paginated?id={Tournament?.Id}";

    protected override string EmptyKey => "NoMatches";

    public override void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.Tournament, out var tournament))
        {
            Tournament = (Tournament)tournament;
        }
    }

    protected override MatchItem ToItem(Match model, IReadOnlyList<MatchItem> previous) => new(model);

    [RelayCommand]
    private Task OpenAsync(MatchItem item) => item.Match.HasResult
        ? Task.CompletedTask
        : navigation.GoToAsync(Routes.CloseMatch, new Dictionary<string, object> { [Routes.MatchId] = item.Match.Id });
}

public sealed class MatchItem(Match match)
{
    public Match Match { get; } = match;

    public string DateText => Match.LocalDate.ToString("g");

    public string ScoreText => Score.Text(Match.GoalsLocal, Match.GoalsVisitor);

    public string ActionText => Localizer.Get(Match.HasResult ? "Closed" : "CloseMatch");
}
