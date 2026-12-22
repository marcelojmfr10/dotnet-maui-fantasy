using System.Net;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Predictions;
using Fantasy.Mobile.Tests.Auth;
using Microsoft.Extensions.Time.Testing;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class PredictionViewModelTests
{
    private const string ListUrl = "GET api/predictions/paginated?id=4&page=1&recordsNumber=20";
    private const string CheckUrl = "GET api/groups/CheckPredictionsForAllMatches/4";
    private const string MemberUrl = "GET api/userGroups/4/ana%40test.com";

    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeApi _api = new();
    private readonly FakeRealtime _realtime = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeTimeProvider _clock = new(Now);
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup() => _culture = new CultureScope("es");

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    [DataRow(601, false)]
    [DataRow(600, true)]
    [DataRow(-60, true)]
    public void Lock_StartsExactlyTenMinutesBefore(int secondsLeft, bool locked) =>
        Assert.AreEqual(locked, new LockTimer(_clock).IsLocked(new Match { Date = Now.UtcDateTime.AddSeconds(secondsLeft) }));

    [TestMethod]
    public void Lock_MatchWithResult_IsLockedEvenIfFuture() =>
        Assert.IsTrue(new LockTimer(_clock).IsLocked(new Match { Date = Now.UtcDateTime.AddDays(1), GoalsLocal = 0 }));

    [TestMethod]
    public void Timer_StoppedPage_IsNotNotified()
    {
        var timer = new LockTimer(_clock);
        var notified = 0;
        timer.Schedule([new Match { Date = Now.UtcDateTime.AddMinutes(11) }], () => notified++);

        timer.Stop();
        _clock.Advance(TimeSpan.FromMinutes(5));

        Assert.AreEqual(0, notified);
    }

    [TestMethod]
    public void Timer_MatchMonthsAway_DoesNotFail()
    {
        var timer = new LockTimer(_clock);

        timer.Schedule([new Match { Date = Now.UtcDateTime.AddMonths(6) }], () => { });

        timer.Stop();
    }

    [TestMethod]
    public async Task List_CreatesMissingPredictions_BeforeLoading()
    {
        await OpenListAsync(minutesLeft: 60);

        CollectionAssert.AreEqual(new[] { CheckUrl[4..], MemberUrl[4..], ListUrl[4..] },
            _api.Handler.Requests.Select(x => x.RequestUri!.PathAndQuery.TrimStart('/')).ToArray());
    }

    [TestMethod]
    public async Task OpenMatch_ActiveMember_Edits()
    {
        var list = await OpenListAsync(minutesLeft: 60);

        await list.Items[0].OpenCommand.ExecuteAsync(null);

        Assert.AreEqual(Routes.PredictionForm, _navigation.Visited.Single());
        Assert.AreEqual(7, _navigation.LastParameters![Routes.PredictionId]);
    }

    [TestMethod]
    public async Task OpenMatch_InactiveMember_IsToldWhy()
    {
        var list = await OpenListAsync(minutesLeft: 60, isActive: false);

        await list.Items[0].OpenCommand.ExecuteAsync(null);

        Assert.AreEqual("No estás activo en este grupo.", _dialogs.Alerts.Single());
        Assert.AreEqual(0, _navigation.Visited.Count);
    }

    [TestMethod]
    public async Task LockedMatch_ShowsEveryonesPredictions_EvenIfInactive()
    {
        var list = await OpenListAsync(minutesLeft: 5, isActive: false);

        await list.Items[0].OpenCommand.ExecuteAsync(null);

        Assert.AreEqual(Routes.MatchPredictions, _navigation.Visited.Single());
    }

    [TestMethod]
    public async Task List_LocksByItself_WhenTimeComes()
    {
        var list = await OpenListAsync(minutesLeft: 11);
        Assert.IsFalse(list.Items[0].IsLocked);

        AdvanceMinutes(2);

        Assert.IsTrue(list.Items[0].IsLocked);
        Assert.AreEqual("Ver predicciones", list.Items[0].ActionText);
    }

    [TestMethod]
    public async Task ReturningFromEdit_ShowsNewScore()
    {
        var list = await OpenListAsync(minutesLeft: 60);
        await list.Items[0].OpenCommand.ExecuteAsync(null);
        _api.On(ListUrl, $"[{Prediction(60, 3, 2)}]");

        await list.OnAppearingAsync();

        Assert.AreEqual("3 : 2", list.Items.Single().ScoreText);
    }

    [TestMethod]
    public async Task Form_Saves_AndGoesBack()
    {
        var form = await OpenFormAsync(minutesLeft: 60);
        _api.On("PUT api/predictions/full", "{}");
        form.GoalsLocal = "2";
        form.GoalsVisitor = "0";

        await form.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("""{"id":7,"tournamentId":9,"groupId":4,"matchId":5,"userId":"u1","goalsLocal":2,"goalsVisitor":0}""",
            _api.Handler.Bodies[^1]);
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    [DataRow("", "1", "Debes ingresar un valor mayor o igual a cero en goles del local")]
    [DataRow("1", "-1", "Debes ingresar un valor mayor o igual a cero en goles del visitante")]
    [DataRow("1", "x", "Debes ingresar un valor mayor o igual a cero en goles del visitante")]
    public async Task Form_InvalidScore_IsNotSent(string local, string visitor, string message)
    {
        var form = await OpenFormAsync(minutesLeft: 60);
        form.GoalsLocal = local;
        form.GoalsVisitor = visitor;

        await form.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual(message, form.ErrorMessage);
        Assert.AreEqual(1, _api.Handler.Requests.Count);
    }

    [TestMethod]
    public async Task Form_LocksWhileEditing_AndDoesNotSend()
    {
        var form = await OpenFormAsync(minutesLeft: 11);
        Assert.IsTrue(form.CanEdit);

        AdvanceMinutes(2);
        form.GoalsLocal = form.GoalsVisitor = "1";
        await form.SaveCommand.ExecuteAsync(null);

        Assert.IsFalse(form.CanEdit);
        Assert.AreEqual(1, _api.Handler.Requests.Count);
    }

    [TestMethod]
    public async Task Form_RejectedByApi_StaysOpen()
    {
        var form = await OpenFormAsync(minutesLeft: 60);
        _api.On("PUT api/predictions/full", "ERR018", HttpStatusCode.BadRequest);
        form.GoalsLocal = form.GoalsVisitor = "1";

        await form.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("Este partido ya no admite predicciones", form.ErrorMessage);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task Form_LoadFails_AllowsRetry()
    {
        var form = new PredictionFormViewModel(_api.Client, _realtime, _clock, _navigation);

        await form.OnAppearingAsync();

        Assert.IsTrue(form.LoadFailed);
        Assert.IsFalse(form.CanEdit);
    }

    [TestMethod]
    public async Task Positions_TiesShareThePlace()
    {
        _api.On("GET api/predictions/positions?id=4&page=1&recordsNumber=20",
            """[{"user":{"email":"a@x"},"points":20},{"user":{"email":"b@x"},"points":20},{"user":{"email":"c@x"},"points":10}]""");
        var positions = new PositionsViewModel(_api.Client, _realtime, _navigation);
        positions.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });

        await positions.OnAppearingAsync();

        CollectionAssert.AreEqual(new int?[] { 1, 1, 3 }, positions.Items.Select(x => x.Place).ToArray());
    }

    [TestMethod]
    public async Task Positions_Search_HidesPlace()
    {
        _api.On("GET api/predictions/positions?id=4&page=1&recordsNumber=20&filter=c", """[{"user":{"email":"c@x"},"points":10}]""");
        var positions = new PositionsViewModel(_api.Client, _realtime, _navigation) { Filter = "c" };
        positions.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });

        await positions.RefreshAsync();

        Assert.IsNull(positions.Items.Single().Place);
    }

    [TestMethod]
    public async Task Balance_AsksForThatPerson()
    {
        _api.On("GET api/predictions/paginatedBalance?id=4&email=c%2B1%40x&page=1&recordsNumber=20", $"[{Prediction(-60, 1, 0, points: 10)}]");
        var balance = new BalanceViewModel(_api.Client, _realtime);
        balance.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4, [Routes.User] = new User { Email = "c+1@x" } });

        await balance.OnAppearingAsync();

        Assert.AreEqual("Puntos: 10", balance.Items.Single().PointsText);
    }

    [TestMethod]
    public async Task List_MatchClosed_ShowsPoints_WhileVisible()
    {
        var list = await OpenListAsync(minutesLeft: 60);
        await list.AppearAsync();
        _api.On(ListUrl, $"[{Prediction(60, 1, 0, points: 10)}]");

        _realtime.Raise(RealtimeKind.Match, 5);
        Assert.AreEqual("Puntos: 10", list.Items.Single().PointsText);

        list.Disappear();
        Assert.AreEqual(0, _realtime.Groups.Count());
    }

    [TestMethod]
    public async Task Form_MatchClosedByAdmin_Locks_AndKeepsTypedGoals()
    {
        var form = await OpenFormAsync(minutesLeft: 60);
        await form.AppearAsync();
        form.GoalsLocal = "3";
        _api.On("GET api/predictions/7", Prediction(5));

        _realtime.Raise(RealtimeKind.Match, 99);
        Assert.IsTrue(form.CanEdit);
        _realtime.Raise(RealtimeKind.Match, 5);

        Assert.IsFalse(form.CanEdit);
        Assert.AreEqual("3", form.GoalsLocal);
    }

    [TestMethod]
    public async Task MatchPredictions_ResultArrives_UpdatesScoreAndPoints()
    {
        const string url = "GET api/predictions/paginatedAllPredictions?id=4&id2=5&page=1&recordsNumber=20";
        _api.On(url, $"[{Prediction(5, 1, 0)}]");
        var list = new MatchPredictionsViewModel(_api.Client, _realtime);
        list.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4, [Routes.Match] = new Match { Id = 5 } });
        await list.AppearAsync();
        _api.On(url, $"[{Prediction(5, 1, 0, points: 10)}]").On("GET api/matches/5", """{"id":5,"goalsLocal":1,"goalsVisitor":0}""");

        _realtime.Raise(RealtimeKind.Match, 5);

        Assert.AreEqual("1 : 0", list.ScoreText);
        Assert.AreEqual("Puntos: 10", list.Items.Single().PointsText);
    }

    // De 30 en 30 segundos, como espera el temporizador.
    private void AdvanceMinutes(int minutes)
    {
        for (var i = 0; i < minutes * 2; i++)
        {
            _clock.Advance(TimeSpan.FromSeconds(30));
        }
    }

    private static string Prediction(int minutesLeft, int? local = null, int? visitor = null, int? points = null) =>
        $$"""
        {"id":7,"tournamentId":9,"groupId":4,"matchId":5,"userId":"u1","goalsLocal":{{local?.ToString() ?? "null"}},"goalsVisitor":{{visitor?.ToString() ?? "null"}},"points":{{points?.ToString() ?? "null"}},
         "match":{"id":5,"date":"{{Now.UtcDateTime.AddMinutes(minutesLeft):yyyy-MM-ddTHH:mm:ss}}","local":{"name":"A"},"visitor":{"name":"B"} } }
        """;

    private async Task<PredictionsViewModel> OpenListAsync(int minutesLeft, bool isActive = true)
    {
        var session = new Session(new FakeTokenStore(), TimeProvider.System);
        await session.SignInAsync(TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1), "User", "ana@test.com"));
        _api.On(CheckUrl).On(MemberUrl, $$"""{"id":1,"isActive":{{(isActive ? "true" : "false")}} }""").On(ListUrl, $"[{Prediction(minutesLeft)}]");
        var list = new PredictionsViewModel(_api.Client, _realtime, session, _clock, _navigation, _dialogs);
        list.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });
        await list.OnAppearingAsync();
        return list;
    }

    private async Task<PredictionFormViewModel> OpenFormAsync(int minutesLeft)
    {
        _api.On("GET api/predictions/7", Prediction(minutesLeft));
        var form = new PredictionFormViewModel(_api.Client, _realtime, _clock, _navigation);
        form.Receive(new Dictionary<string, object> { [Routes.PredictionId] = 7, [Routes.GroupId] = 4 });
        await form.OnAppearingAsync();
        return form;
    }
}
