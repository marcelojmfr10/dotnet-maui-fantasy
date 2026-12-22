using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Realtime;
using Fantasy.Mobile.Core.Resources;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Pages;

namespace Fantasy.Mobile;

public partial class App : Application
{
    private readonly Session _session;
    private readonly IDialogService _dialogs;
    private readonly IRealtimeService _realtime;
    private Window? _window;

    public App(Session session, IDialogService dialogs, IRealtimeService realtime)
    {
        InitializeComponent();
        _session = session;
        _dialogs = dialogs;
        _realtime = realtime;
        _session.Changed += (_, _) => MainThread.BeginInvokeOnMainThread(ShowCurrentShell);
        _session.Expired += (_, _) => MainThread.BeginInvokeOnMainThread(async () =>
            await _dialogs.AlertAsync(Localizer.Get("Login"), Localizer.Get("SessionExpired")));
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // Android puede recrear la ventana con el proceso vivo: la sesión ya está cargada.
        _window = new Window(_session.IsAuthenticated ? CreateAppShell() : new LoadingPage());

        // En segundo plano se desconecta, para no gastar batería ni datos.
        _realtime.Start();
        _window.Resumed += (_, _) => _realtime.Start();
        _window.Stopped += (_, _) => _realtime.Stop();

        if (!_session.IsAuthenticated)
        {
            _ = RestoreSessionAsync();
        }

        return _window;
    }

    private AppShell CreateAppShell() => new(_session.User is { IsAdmin: true });

    private async Task RestoreSessionAsync()
    {
        await _session.RestoreAsync();
        ShowCurrentShell();
    }

    // Un Shell nuevo en cada cambio de sesión: así no quedan pantallas con datos del usuario anterior.
    private void ShowCurrentShell()
    {
        if (_window is null)
        {
            return;
        }

        if (_session.IsAuthenticated)
        {
            if (_window.Page is not AppShell)
            {
                _window.Page = CreateAppShell();
            }
        }
        else if (_window.Page is not AuthShell)
        {
            _window.Page = new AuthShell();
        }
    }
}
