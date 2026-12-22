namespace Fantasy.Mobile.Core.Realtime;

public enum RealtimeKind
{
    /// <summary>Cambiaron los miembros del grupo.</summary>
    Members,

    /// <summary>Se creó, cambió, cerró o borró un partido.</summary>
    Match,

    /// <summary>La persona fue añadida a un grupo.</summary>
    Groups,

    /// <summary>Volvió la conexión: pudo perderse algún aviso.</summary>
    Reconnected
}

/// <summary>Avisos solo con Ids, nunca con datos: quien los recibe vuelve a pedirlos al API.</summary>
public readonly record struct RealtimeMessage(RealtimeKind Kind, int Id = 0);

public interface IRealtimeService
{
    /// <summary>Conecta mientras haya sesión. Se llama con la app en primer plano.</summary>
    void Start();

    /// <summary>Desconecta: la app pasa a segundo plano.</summary>
    void Stop();

    /// <summary>
    /// Recibe avisos hasta que se libere el resultado, en el mismo hilo (de interfaz) desde el que se llama.
    /// Con <paramref name="groupId"/>, también los de ese grupo y su torneo.
    /// </summary>
    IDisposable Listen(int? groupId, Action<RealtimeMessage> onMessage);
}
