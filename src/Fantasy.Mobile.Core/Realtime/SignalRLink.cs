using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Microsoft.AspNetCore.SignalR.Client;

namespace Fantasy.Mobile.Core.Realtime;

/// <summary>Contrato de <c>HubEvents</c> del backend.</summary>
public sealed class SignalRLink : IHubLink
{
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly HubConnection _connection;

    public SignalRLink(ApiSettings settings, Session session)
    {
        _connection = new HubConnectionBuilder()
            .WithUrl(new Uri(settings.BaseUrl, "hubs/fantasy"), options => options.AccessTokenProvider = () => Task.FromResult(session.Token))
            .Build();
        _connection.Closed += _ =>
        {
            _closed.TrySetResult();
            return Task.CompletedTask;
        };
    }

    public Task Closed => _closed.Task;

    public Task ConnectAsync(Action<RealtimeMessage> onMessage, CancellationToken cancellationToken)
    {
        _connection.On<int>("MembersChanged", groupId => onMessage(new(RealtimeKind.Members, groupId)));
        _connection.On<int, int>("MatchChanged", (_, matchId) => onMessage(new(RealtimeKind.Match, matchId)));
        _connection.On("GroupsChanged", () => onMessage(new(RealtimeKind.Groups)));
        return _connection.StartAsync(cancellationToken);
    }

    public Task SubscribeGroupAsync(int groupId) => _connection.InvokeAsync("SubscribeGroup", groupId);

    public Task UnsubscribeGroupAsync(int groupId) => _connection.InvokeAsync("UnsubscribeGroup", groupId);

    public ValueTask DisposeAsync() => _connection.DisposeAsync();
}
