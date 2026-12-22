using Fantasy.Mobile.Core.Auth;
using Microsoft.Extensions.Logging;

namespace Fantasy.Mobile.Core.Realtime;

public sealed class RealtimeService : IRealtimeService
{
    private readonly Session _session;
    private readonly Func<IHubLink> _createLink;
    private readonly TimeProvider _clock;
    private readonly ILogger<RealtimeService> _logger;

    private readonly Lock _lock = new();
    private readonly List<Listener> _listeners = [];
    private CancellationTokenSource? _running;
    private IHubLink? _link;
    private bool _isForeground;
    private bool _wasConnected;

    public RealtimeService(Session session, Func<IHubLink> createLink, TimeProvider clock, ILogger<RealtimeService> logger)
    {
        _session = session;
        _createLink = createLink;
        _clock = clock;
        _logger = logger;

        // El token viaja al conectar: al entrar o salir hay que empezar de nuevo.
        _session.Changed += (_, _) =>
        {
            Disconnect();
            _wasConnected = false;
            Connect();
        };
    }

    public void Start()
    {
        _isForeground = true;
        Connect();
    }

    public void Stop()
    {
        _isForeground = false;
        Disconnect();
    }

    public IDisposable Listen(int? groupId, Action<RealtimeMessage> onMessage)
    {
        var listener = new Listener(this, groupId, onMessage, SynchronizationContext.Current);
        IHubLink? link;
        lock (_lock)
        {
            link = groupId is null || HasGroup(groupId) ? null : _link;
            _listeners.Add(listener);
        }

        // Sin conexión no hace falta: se suscribe al conectar.
        if (link is not null)
        {
            _ = TryAsync(() => link.SubscribeGroupAsync(groupId!.Value));
        }

        return listener;
    }

    private void Remove(Listener listener)
    {
        IHubLink? link;
        lock (_lock)
        {
            // Varias pantallas pueden seguir el mismo grupo.
            link = _listeners.Remove(listener) && listener.GroupId is not null && !HasGroup(listener.GroupId) ? _link : null;
        }

        if (link is not null)
        {
            _ = TryAsync(() => link.UnsubscribeGroupAsync(listener.GroupId!.Value));
        }
    }

    private bool HasGroup(int? groupId) => _listeners.Exists(x => x.GroupId == groupId);

    private void Connect()
    {
        CancellationTokenSource running;
        lock (_lock)
        {
            if (_running is not null || !_isForeground || !_session.IsAuthenticated)
            {
                return;
            }

            running = _running = new CancellationTokenSource();
        }

        _ = RunAsync(running.Token);
    }

    private void Disconnect()
    {
        CancellationTokenSource? running;
        lock (_lock)
        {
            running = _running;
            _running = null;
            _link = null;
        }

        running?.Cancel();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var failures = 0;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var link = _createLink();
                await link.ConnectAsync(message => Raise(message, cancellationToken), cancellationToken);
                await OnConnectedAsync(link, failures > 0, cancellationToken);
                failures = 0;
                await link.Closed.WaitAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogDebug(exception, "Sin conexión en tiempo real.");
            }

            lock (_lock)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return;
                }

                _link = null;
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, failures++ * 3 + 1)), _clock, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task OnConnectedAsync(IHubLink link, bool hadFailures, CancellationToken cancellationToken)
    {
        int[] groups;
        bool notify;
        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _link = link;
            groups = _listeners.Where(x => x.GroupId is not null).Select(x => x.GroupId!.Value).Distinct().ToArray();
            notify = _wasConnected || hadFailures;
            _wasConnected = true;
        }

        foreach (var groupId in groups)
        {
            await link.SubscribeGroupAsync(groupId);
        }

        if (notify)
        {
            Raise(new(RealtimeKind.Reconnected), cancellationToken);
        }
    }

    private void Raise(RealtimeMessage message, CancellationToken cancellationToken)
    {
        Listener[] listeners;
        lock (_lock)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            listeners = _listeners.Where(x => message.Kind != RealtimeKind.Members || x.GroupId == message.Id).ToArray();
        }

        foreach (var listener in listeners)
        {
            listener.Notify(message);
        }
    }

    private async Task TryAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            // Si se cayó la conexión, la siguiente se suscribe de nuevo.
            _logger.LogDebug(exception, "No se pudo cambiar la suscripción.");
        }
    }

    private sealed class Listener(RealtimeService owner, int? groupId, Action<RealtimeMessage> onMessage,
        SynchronizationContext? context) : IDisposable
    {
        private volatile bool _isDisposed;

        public int? GroupId { get; } = groupId;

        public void Notify(RealtimeMessage message)
        {
            if (context is null)
            {
                Deliver(message);
            }
            else
            {
                context.Post(_ => Deliver(message), null);
            }
        }

        public void Dispose()
        {
            _isDisposed = true;
            owner.Remove(this);
        }

        private void Deliver(RealtimeMessage message)
        {
            if (!_isDisposed)
            {
                onMessage(message);
            }
        }
    }
}
