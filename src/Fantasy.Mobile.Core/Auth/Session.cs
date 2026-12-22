namespace Fantasy.Mobile.Core.Auth;

/// <summary>Sesión actual. Es la única que lee y escribe el token.</summary>
public sealed class Session(ITokenStore tokenStore, TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private string? _token;

    public event EventHandler? Changed;

    /// <summary>El API rechazó el token: hay que volver al login.</summary>
    public event EventHandler? Expired;

    public AuthUser? User { get; private set; }

    public bool IsAuthenticated => User is not null;

    public string? Token
    {
        get
        {
            lock (_lock)
            {
                return _token;
            }
        }
    }

    /// <summary>Recupera la sesión guardada al abrir la app.</summary>
    public async Task RestoreAsync()
    {
        var token = await tokenStore.GetAsync();
        if (token is null)
        {
            return;
        }

        var user = ReadValid(token);
        if (user is null)
        {
            tokenStore.Remove();
            return;
        }

        Set(token, user);
    }

    /// <returns><c>false</c> si el token no es válido; la sesión no cambia.</returns>
    public async Task<bool> SignInAsync(string token)
    {
        var user = ReadValid(token);
        if (user is null)
        {
            return false;
        }

        await tokenStore.SaveAsync(token);
        Set(token, user);
        return true;
    }

    public void SignOut()
    {
        tokenStore.Remove();
        Set(null, null);
    }

    /// <summary>
    /// Cierra la sesión si <paramref name="rejectedToken"/> sigue siendo el actual: un 401 tardío
    /// de una sesión anterior no debe cerrar la nueva, y varios 401 a la vez avisan una sola vez.
    /// </summary>
    public void Expire(string rejectedToken)
    {
        lock (_lock)
        {
            if (_token != rejectedToken)
            {
                return;
            }

            _token = null;
            User = null;
        }

        tokenStore.Remove();
        Changed?.Invoke(this, EventArgs.Empty);
        Expired?.Invoke(this, EventArgs.Empty);
    }

    private AuthUser? ReadValid(string token) =>
        AuthUser.FromToken(token) is { } user && user.Expiration > timeProvider.GetUtcNow() ? user : null;

    private void Set(string? token, AuthUser? user)
    {
        lock (_lock)
        {
            _token = token;
            User = user;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }
}
