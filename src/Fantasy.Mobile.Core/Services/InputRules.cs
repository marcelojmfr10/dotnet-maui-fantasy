using System.Net.Mail;
using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Core.Services;

/// <summary>Validaciones previas al envío. Cada método devuelve el texto del error o <c>null</c>.</summary>
public static class InputRules
{
    // Las mismas reglas de Identity en el backend (Program.cs) y el máximo de UserDTO.
    private const int PasswordMin = 8;
    private const int PasswordMax = 20;

    public static string? Required(string? value, string fieldKey) =>
        string.IsNullOrWhiteSpace(value) ? Localizer.Format("RequiredField", Localizer.Get(fieldKey)) : null;

    public static string? MaxLength(string value, int max, string fieldKey) =>
        value.Trim().Length > max ? Localizer.Format("MaxLength", Localizer.Get(fieldKey), max) : null;

    public static string? Email(string? value) =>
        Required(value, "Email") ??
        (MailAddress.TryCreate(value!.Trim(), out var address) && address.Address == value.Trim()
            ? null
            : Localizer.Get("ValidEmail"));

    public static string? NewPassword(string? value, string? confirmation)
    {
        if (string.IsNullOrEmpty(value))
        {
            return Required(value, "Password");
        }

        var isValid = value.Length is >= PasswordMin and <= PasswordMax
            && value.Any(char.IsAsciiLetterUpper)
            && value.Any(char.IsAsciiLetterLower)
            && value.Any(char.IsAsciiDigit)
            && value.Any(x => !char.IsAsciiLetterOrDigit(x));

        return !isValid ? Localizer.Format("PasswordRules", PasswordMin, PasswordMax)
            : value != confirmation ? Localizer.Get("PasswordAndConfirmationDifferent")
            : null;
    }
}
