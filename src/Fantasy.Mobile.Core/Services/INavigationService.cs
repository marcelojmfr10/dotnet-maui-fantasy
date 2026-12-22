namespace Fantasy.Mobile.Core.Services;

public interface INavigationService
{
    Task GoToAsync(string route, IDictionary<string, object>? parameters = null);

    Task GoBackAsync();
}

public static class Routes
{
    public const string Register = "register";
    public const string RecoverPassword = "recover-password";
    public const string ResendConfirmation = "resend-confirmation";
    public const string EditProfile = "edit-profile";
    public const string ChangePassword = "change-password";
    public const string GroupDetails = "group";
    public const string GroupForm = "group-form";
    public const string GroupMembers = "group-members";
    public const string JoinGroup = "join-group";
    public const string Predictions = "predictions";
    public const string PredictionForm = "prediction-form";
    public const string MatchPredictions = "match-predictions";
    public const string Positions = "positions";
    public const string Balance = "balance";
    public const string TournamentMatches = "tournament-matches";
    public const string CloseMatch = "close-match";

    /// <summary>Parámetro con el Id del grupo, para las páginas de grupos.</summary>
    public const string GroupId = "groupId";

    public const string PredictionId = "predictionId";

    public const string MatchId = "matchId";

    /// <summary>Parámetro con el torneo completo (<c>Tournament</c>).</summary>
    public const string Tournament = "tournament";

    /// <summary>Parámetro con el partido completo (<c>Match</c>).</summary>
    public const string Match = "match";

    /// <summary>Parámetro con la persona (<c>User</c>).</summary>
    public const string User = "user";
}
