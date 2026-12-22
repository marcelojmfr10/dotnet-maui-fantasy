namespace Fantasy.Mobile.Core.Auth;

/// <summary>Almacén cifrado del token en el dispositivo.</summary>
public interface ITokenStore
{
    Task<string?> GetAsync();

    Task SaveAsync(string token);

    void Remove();
}
