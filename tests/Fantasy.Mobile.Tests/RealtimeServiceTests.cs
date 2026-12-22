using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Tests.Auth;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

namespace Fantasy.Mobile.Tests;

[TestClass]
public class RealtimeServiceTests
{
    private readonly List<FakeLink> _links = [];
    private readonly List<RealtimeMessage> _received = [];
    private readonly FakeTimeProvider _clock = new();
    private readonly Session _session = new(new FakeTokenStore(), TimeProvider.System);
    private readonly RealtimeService _realtime;
    private bool _isOffline;

    public RealtimeServiceTests() =>
        _realtime = new RealtimeService(_session, CreateLink, _clock, NullLogger<RealtimeService>.Instance);

    private FakeLink Link => _links[^1];

    [TestMethod]
    public async Task ConnectsOnlyInForegroundAndSignedIn()
    {
        _realtime.Start();
        Assert.AreEqual(0, _links.Count);

        await SignInAsync();
        Assert.AreEqual(1, _links.Count);

        _session.SignOut();
        Assert.IsTrue(Link.IsDisposed);
        Assert.AreEqual(1, _links.Count);
    }

    [TestMethod]
    public async Task Background_Disconnects_AndResumeNotifies()
    {
        await StartAsync();
        _realtime.Listen(null, _received.Add);

        _realtime.Stop();
        Assert.IsTrue(Link.IsDisposed);
        _realtime.Start();

        Assert.AreEqual(2, _links.Count);
        Assert.AreEqual(RealtimeKind.Reconnected, _received.Single().Kind);
    }

    [TestMethod]
    public async Task FirstConnection_DoesNotNotify()
    {
        _realtime.Listen(4, _received.Add);
        await StartAsync();

        Assert.AreEqual(0, _received.Count);
        CollectionAssert.AreEqual(new[] { "+4" }, Link.Calls);
    }

    [TestMethod]
    public async Task LostConnection_RetriesUntilBack_AndRejoinsGroups()
    {
        await StartAsync();
        _realtime.Listen(4, _received.Add);

        _isOffline = true;
        Link.Close();
        _clock.Advance(TimeSpan.FromSeconds(1));
        Assert.AreEqual(0, _received.Count);

        _isOffline = false;
        _clock.Advance(TimeSpan.FromSeconds(10));

        CollectionAssert.AreEqual(new[] { "+4" }, Link.Calls);
        Assert.AreEqual(RealtimeKind.Reconnected, _received.Single().Kind);
    }

    [TestMethod]
    public async Task Group_IsLeft_WhenLastScreenStopsListening()
    {
        await StartAsync();
        var first = _realtime.Listen(4, _received.Add);
        var second = _realtime.Listen(4, _received.Add);

        first.Dispose();
        CollectionAssert.AreEqual(new[] { "+4" }, Link.Calls);
        second.Dispose();
        second.Dispose();

        CollectionAssert.AreEqual(new[] { "+4", "-4" }, Link.Calls);
    }

    [TestMethod]
    public async Task Members_ReachOnlyThatGroup()
    {
        await StartAsync();
        _realtime.Listen(4, _received.Add);

        Link.Send(new(RealtimeKind.Members, 5));
        Link.Send(new(RealtimeKind.Members, 4));

        Assert.AreEqual(4, _received.Single().Id);
    }

    [TestMethod]
    public async Task OldConnection_CannotNotify_AfterSignOut()
    {
        await StartAsync();
        _realtime.Listen(null, _received.Add);
        var old = Link;

        _session.SignOut();
        old.Send(new(RealtimeKind.Groups));

        Assert.AreEqual(0, _received.Count);
    }

    private FakeLink CreateLink()
    {
        var link = new FakeLink(_isOffline);
        _links.Add(link);
        return link;
    }

    private Task StartAsync()
    {
        _realtime.Start();
        return SignInAsync();
    }

    private Task SignInAsync() => _session.SignInAsync(TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1)));

    private sealed class FakeLink(bool isOffline) : IHubLink
    {
        private readonly TaskCompletionSource _closed = new();
        private Action<RealtimeMessage>? _onMessage;

        public List<string> Calls { get; } = [];

        public bool IsDisposed { get; private set; }

        public Task Closed => _closed.Task;

        public Task ConnectAsync(Action<RealtimeMessage> onMessage, CancellationToken cancellationToken)
        {
            _onMessage = onMessage;
            return isOffline ? Task.FromException(new HttpRequestException()) : Task.CompletedTask;
        }

        public Task SubscribeGroupAsync(int groupId) => Record($"+{groupId}");

        public Task UnsubscribeGroupAsync(int groupId) => Record($"-{groupId}");

        public void Send(RealtimeMessage message) => _onMessage!(message);

        public void Close() => _closed.SetResult();

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }

        private Task Record(string call)
        {
            Calls.Add(call);
            return Task.CompletedTask;
        }
    }
}
