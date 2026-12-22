using System.Text.RegularExpressions;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Resources;
using Group = Fantasy.Mobile.Core.Models.Group;

namespace Fantasy.Mobile.Core.ViewModels.Groups;

public static partial class GroupInvitation
{
    public static string Text(Group group, ApiSettings settings) =>
        Localizer.Format("InvitationText", group.Name, group.Code, settings.InvitationUrl(group.Code));

    /// <summary>Acepta el código solo o el enlace (o mensaje) de invitación completo.</summary>
    public static string? ReadCode(string input)
    {
        input = input.Trim();
        var link = LinkPattern().Match(input);
        var code = link.Success ? link.Groups[1].Value : input;
        return CodePattern().IsMatch(code) ? code.ToUpperInvariant() : null;
    }

    [GeneratedRegex(@"[?&]code=([A-Za-z0-9]{6})(?![A-Za-z0-9])")]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"^[A-Za-z0-9]{6}$")]
    private static partial Regex CodePattern();
}
