using System.Net;
using Fantasy.Mobile.Core;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Microsoft.Extensions.DependencyInjection;

namespace Fantasy.Mobile.Tests.Auth;

[TestClass]
public class SessionTests
{
    private readonly FakeTokenStore _store = new();
    private readonly string _valid = TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1));
    private Session _session = null!;
    private int _expired;

    [TestInitialize]
    public void Setup()
    {
        _session = new Session(_store, TimeProvider.System);
        _session.Expired += (_, _) => _expired++;
    }

    [TestMethod]
    public async Task SignIn_SavesToken_AndRestores()
    {
        Assert.IsTrue(await _session.SignInAsync(_valid));

        var reopened = new Session(_store, TimeProvider.System);
        await reopened.RestoreAsync();

        Assert.AreEqual("ana@test.com", reopened.User!.Email);
        Assert.AreEqual(_valid, reopened.Token);
    }

    [TestMethod]
    public async Task Restore_DiscardsExpiredToken()
    {
        _store.Token = TestTokens.Create(DateTimeOffset.UtcNow.AddSeconds(-1));

        await _session.RestoreAsync();

        Assert.IsFalse(_session.IsAuthenticated);
        Assert.IsNull(_store.Token);
    }

    [TestMethod]
    public async Task SignIn_RejectsUnreadableToken()
    {
        Assert.IsFalse(await _session.SignInAsync("basura"));
        Assert.IsNull(_store.Token);
    }

    [TestMethod]
    public async Task SignOut_ForgetsToken()
    {
        await _session.SignInAsync(_valid);

        _session.SignOut();

        Assert.IsFalse(_session.IsAuthenticated);
        Assert.IsNull(_session.Token);
        Assert.IsNull(_store.Token);
        Assert.AreEqual(0, _expired);
    }

    [TestMethod]
    public async Task Request_CarriesToken_And401ExpiresSessionOnce()
    {
        await _session.SignInAsync(_valid);
        var handler = FakeHttpHandler.Returning(HttpStatusCode.Unauthorized);
        var api = CreateApi(handler);

        var results = await Task.WhenAll(api.GetAsync("api/a"), api.GetAsync("api/b"));

        Assert.AreEqual($"Bearer {_valid}", handler.Requests[0].Headers.Authorization!.ToString());
        Assert.IsTrue(results.All(x => x.Error!.Kind == ApiErrorKind.Unauthorized));
        Assert.IsFalse(_session.IsAuthenticated);
        Assert.IsNull(_store.Token);
        Assert.AreEqual(1, _expired);
    }

    [TestMethod]
    public async Task Late401_FromOldToken_KeepsNewSession()
    {
        await _session.SignInAsync(_valid);

        _session.Expire("token-anterior");

        Assert.IsTrue(_session.IsAuthenticated);
        Assert.AreEqual(0, _expired);
    }

    [TestMethod]
    public async Task Anonymous401_DoesNotRaiseExpired()
    {
        var handler = FakeHttpHandler.Returning(HttpStatusCode.Unauthorized);

        await CreateApi(handler).GetAsync("api/a");

        Assert.IsNull(handler.Requests[0].Headers.Authorization);
        Assert.AreEqual(0, _expired);
    }

    [TestMethod]
    public void Core_ResolvesFromContainer()
    {
        using var provider = new ServiceCollection()
            .AddFantasyCore(ApiSettings.Production)
            .AddSingleton<ITokenStore>(_store)
            .BuildServiceProvider(validateScopes: true);

        Assert.IsNotNull(provider.GetRequiredService<IApiClient>());
    }

    private ApiClient CreateApi(HttpMessageHandler handler) =>
        new(new HttpClient(new AuthHeaderHandler(_session) { InnerHandler = handler }) { BaseAddress = new Uri("http://test/") });
}
