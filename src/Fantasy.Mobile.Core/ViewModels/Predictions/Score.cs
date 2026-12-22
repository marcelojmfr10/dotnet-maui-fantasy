using System.Globalization;
using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

public static class Score
{
    public static string Text(int? local, int? visitor) => $"{local?.ToString() ?? "-"} : {visitor?.ToString() ?? "-"}";

    /// <returns>Los goles escritos, o <c>null</c> si no es un número mayor o igual a cero.</returns>
    public static int? Read(string? text) =>
        int.TryParse(text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var goals) ? goals : null;

    public static string Points(int? points) => $"{Localizer.Get("Points")}: {points?.ToString() ?? "-"}";
}
