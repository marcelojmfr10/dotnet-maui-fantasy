namespace Fantasy.Mobile.Core.Realtime;

/// <summary>Una conexión con el hub. No se reutiliza: tras cerrarse se crea otra.</summary>
public interface IHubLink : IAsyncDisposable
{
    /// <summary>Termina cuando se pierde la conexión.</summary>
    Task Closed { get; }

    Task ConnectAsync(Action<RealtimeMessage> onMessage, CancellationToken cancellationToken);

    Task SubscribeGroupAsync(int groupId);

    Task UnsubscribeGroupAsync(int groupId);
}
