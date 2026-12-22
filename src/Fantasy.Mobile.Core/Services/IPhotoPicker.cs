namespace Fantasy.Mobile.Core.Services;

public interface IPhotoPicker
{
    /// <summary>Deja elegir una foto y la devuelve en JPG, reducida y con la orientación corregida.</summary>
    /// <returns><c>null</c> si el usuario cancela.</returns>
    /// <exception cref="InvalidPhotoException">El archivo elegido no se puede leer como imagen.</exception>
    Task<byte[]?> PickAsync();
}

public sealed class InvalidPhotoException(Exception? inner = null) : Exception("La imagen no se puede leer.", inner);
