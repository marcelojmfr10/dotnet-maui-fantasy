using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Core.Services;

/// <summary>Bloqueo de pronósticos: 10 minutos antes del partido, igual que en el API.</summary>
public sealed class LockTimer(TimeProvider clock)
{
    private static readonly TimeSpan LockBefore = TimeSpan.FromMinutes(10);

    // En tramos cortos: el sistema puede frenar la espera con la pantalla apagada.
    private static readonly TimeSpan MaxWait = TimeSpan.FromSeconds(30);

    private CancellationTokenSource? _waiting;

    public bool IsLocked(Match match) =>
        match.IsClosed || match.GoalsLocal is not null || match.GoalsVisitor is not null || TimeLeft(match) <= TimeSpan.Zero;

    /// <summary>Llama a <paramref name="onLock"/> cuando se bloquee el siguiente partido. Reemplaza al aviso anterior.</summary>
    public void Schedule(IEnumerable<Match> matches, Action onLock)
    {
        Stop();
        var next = matches.Where(x => !IsLocked(x)).MinBy(x => x.Date);
        if (next is not null)
        {
            _waiting = new CancellationTokenSource();
            _ = WaitAsync(next, onLock, _waiting.Token);
        }
    }

    public void Stop()
    {
        _waiting?.Cancel();
        _waiting = null;
    }

    private TimeSpan TimeLeft(Match match) => match.Date - LockBefore - clock.GetUtcNow().UtcDateTime;

    private async Task WaitAsync(Match match, Action onLock, CancellationToken cancellationToken)
    {
        try
        {
            while (TimeLeft(match) is var left && left > TimeSpan.Zero)
            {
                // El margen evita despertar unos milisegundos antes del límite.
                left += TimeSpan.FromMilliseconds(50);
                await Task.Delay(left < MaxWait ? left : MaxWait, clock, cancellationToken);
            }

            onLock();
        }
        catch (OperationCanceledException)
        {
        }
    }
}
