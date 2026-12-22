using System.Globalization;
using System.Resources;

namespace Fantasy.Mobile.Core.Resources;

/// <summary>Textos de <c>Strings.resx</c> (inglés) y <c>Strings.es.resx</c> en el idioma del dispositivo.</summary>
public static class Localizer
{
    public static ResourceManager Resources { get; } =
        new("Fantasy.Mobile.Core.Resources.Strings", typeof(Localizer).Assembly);

    public static string? Find(string key) => Resources.GetString(key, CultureInfo.CurrentUICulture);

    /// <summary>Si la clave no existe devuelve la propia clave, para que se note en pantalla.</summary>
    public static string Get(string key) => Find(key) ?? key;

    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);
}
