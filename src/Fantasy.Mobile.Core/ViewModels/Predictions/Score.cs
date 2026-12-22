using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Core.ViewModels.Predictions;

public static class Score
{
    public static string Text(int? local, int? visitor) => $"{local?.ToString() ?? "-"} : {visitor?.ToString() ?? "-"}";

    public static string Points(int? points) => $"{Localizer.Get("Points")}: {points?.ToString() ?? "-"}";
}
