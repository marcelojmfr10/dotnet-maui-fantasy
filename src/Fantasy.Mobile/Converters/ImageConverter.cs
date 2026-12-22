using System.Globalization;

namespace Fantasy.Mobile.Converters;

/// <summary>URL o bytes a imagen; si no hay ninguna, la imagen por defecto.</summary>
public sealed class ImageConverter : IValueConverter, IMultiValueConverter
{
    private const string Default = "noimage.png";

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        byte[] { Length: > 0 } bytes => ImageSource.FromStream(() => new MemoryStream(bytes)),
        string url when Uri.TryCreate(url, UriKind.Absolute, out var uri) => ImageSource.FromUri(uri),
        _ => ImageSource.FromFile(Default)
    };

    /// <summary>Usa el primer valor que tenga imagen.</summary>
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        Convert(values?.FirstOrDefault(x => x is byte[] or string { Length: > 0 }), targetType, parameter, culture);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
