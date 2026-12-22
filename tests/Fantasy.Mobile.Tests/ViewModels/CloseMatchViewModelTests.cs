using System.Net;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Matches;
using Microsoft.Extensions.Time.Testing;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class CloseMatchViewModelTests
{
    private const string MatchUrl = "GET api/matches/5";
    private const string SaveUrl = "PUT api/matches/full";
    private const string Date = "2026-12-22T20:48:22.8612345";

    private readonly FakeApi _api = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogs _dialogs = new() { Answer = true };
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 22, 23, 0, 0, TimeSpan.Zero));
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup() => _culture = new CultureScope("es");

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    public async Task Close_SendsResult_WithOriginalDateUntouched()
    {
        var close = await OpenAsync("2", "1");
        _api.On(SaveUrl, "{}");

        await close.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual(
            $$"""{"id":5,"tournamentId":9,"date":"{{Date}}","isActive":true,"localId":1,"visitorId":2,"goalsLocal":2,"goalsVisitor":1}""",
            _api.Handler.Bodies[^1]);
        Assert.AreEqual(1, _navigation.Backs);
        Assert.IsTrue(_dialogs.LastQuestion!.StartsWith("Tigres 2 : 1 Leones."));
    }

    [TestMethod]
    public async Task Close_NotConfirmed_SendsNothing()
    {
        var close = await OpenAsync("2", "1");
        _dialogs.Answer = false;

        await close.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual(1, _api.Handler.Requests.Count);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task Close_AlreadyClosedBySomeoneElse_IsNotOverwritten()
    {
        var close = await OpenAsync("2", "1");
        _api.On(MatchUrl, Match(Date, goals: 0));

        await close.SaveCommand.ExecuteAsync(null);

        Assert.IsFalse(_api.Handler.Requests.Exists(x => x.Method == HttpMethod.Put));
        Assert.IsTrue(close.IsClosed);
        Assert.AreEqual("0", close.GoalsLocal, "Se muestra el resultado real, no el escrito");
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task Close_DateChangedMeanwhile_KeepsTheNewDate()
    {
        var close = await OpenAsync("2", "1");
        _api.On(MatchUrl, Match("2026-12-22T21:00:00")).On(SaveUrl, "{}");

        await close.SaveCommand.ExecuteAsync(null);

        StringAssert.Contains(_api.Handler.Bodies[^1], "\"date\":\"2026-12-22T21:00:00\"");
    }

    [TestMethod]
    public async Task Close_MatchNotStarted_Warns()
    {
        _clock.SetUtcNow(new DateTimeOffset(2026, 12, 22, 23, 0, 0, TimeSpan.Zero));
        var close = await OpenAsync("2", "1", "2026-12-23T10:00:00");
        _dialogs.Answer = false;

        await close.SaveCommand.ExecuteAsync(null);

        StringAssert.Contains(_dialogs.LastQuestion, "aún no ha empezado");
    }

    [TestMethod]
    [DataRow("", "1", "Debes ingresar un valor mayor o igual a cero en goles del local")]
    [DataRow("1", "", "Debes ingresar un valor mayor o igual a cero en goles del visitante")]
    public async Task Close_IncompleteScore_IsNotAsked(string local, string visitor, string message)
    {
        var close = await OpenAsync(local, visitor);

        await close.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual(message, close.ErrorMessage);
        Assert.IsNull(_dialogs.LastQuestion);
    }

    [TestMethod]
    public async Task Close_Forbidden_StaysOpenWithError()
    {
        var close = await OpenAsync("2", "1");
        _api.On(SaveUrl, "", HttpStatusCode.Forbidden);

        await close.SaveCommand.ExecuteAsync(null);

        Assert.IsTrue(close.HasError);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task List_OnlyOpensMatchesWithoutResult()
    {
        _api.On("GET api/matches/paginated?id=9&page=1&recordsNumber=20", $"[{Match(Date)},{Match(Date, goals: 0)}]");
        var list = new TournamentMatchesViewModel(_api.Client, _navigation);
        list.Receive(new Dictionary<string, object> { [Routes.Tournament] = new Tournament { Id = 9 } });
        await list.OnAppearingAsync();

        await list.OpenCommand.ExecuteAsync(list.Items[1]);
        Assert.AreEqual(0, _navigation.Visited.Count);
        await list.OpenCommand.ExecuteAsync(list.Items[0]);

        Assert.AreEqual(Routes.CloseMatch, _navigation.Visited.Single());
        Assert.AreEqual("Cerrado", list.Items[1].ActionText);
    }

    private static string Match(string date, int? goals = null) =>
        $$"""
        {"id":5,"tournamentId":9,"date":"{{date}}","isActive":true,"isClosed":{{(goals is null ? "false" : "true")}},"localId":1,"visitorId":2,
         "goalsLocal":{{goals?.ToString() ?? "null"}},"goalsVisitor":{{goals?.ToString() ?? "null"}},"local":{"name":"Tigres"},"visitor":{"name":"Leones"} }
        """;

    private async Task<CloseMatchViewModel> OpenAsync(string local, string visitor, string date = Date)
    {
        _api.On(MatchUrl, Match(date));
        var close = new CloseMatchViewModel(_api.Client, _clock, _navigation, _dialogs);
        close.Receive(new Dictionary<string, object> { [Routes.MatchId] = 5 });
        await close.OnAppearingAsync();
        close.GoalsLocal = local;
        close.GoalsVisitor = visitor;
        return close;
    }
}
