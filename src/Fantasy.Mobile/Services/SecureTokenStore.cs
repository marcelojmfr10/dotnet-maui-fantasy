using Fantasy.Mobile.Core.Auth;

namespace Fantasy.Mobile.Services;

public sealed class SecureTokenStore(ISecureStorage storage) : ITokenStore
{
    private const string Key = "token";

    public async Task<string?> GetAsync()
    {
        try
        {
            return await storage.GetAsync(Key);
        }
        catch (Exception)
        {
            // Android puede invalidar la clave de cifrado (restauración, cambio de bloqueo):
            // lo guardado ya no se puede leer y hay que iniciar sesión de nuevo.
            storage.Remove(Key);
            return null;
        }
    }

    public Task SaveAsync(string token) => storage.SetAsync(Key, token);

    public void Remove() => storage.Remove(Key);
}
