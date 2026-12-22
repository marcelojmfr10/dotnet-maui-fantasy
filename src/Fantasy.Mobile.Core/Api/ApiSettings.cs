namespace Fantasy.Mobile.Core.Api;

/// <param name="WebUrl">Frontend web, para los enlaces que se comparten.</param>
public sealed record ApiSettings(Uri BaseUrl, Uri WebUrl)
{
    /// <summary>Backend local visto desde el emulador (perfil <c>http</c>).</summary>
    public static ApiSettings Emulator { get; } = new(new Uri("http://10.0.2.2:5202/"), new Uri("https://localhost:7036/"));

    public static ApiSettings Production { get; } =
        new(new Uri("https://mundialbackend-gzeee5bcf0agd7h5.centralus-01.azurewebsites.net/"),
            new Uri("https://mundialfrontend-c4e5h4h9bygxf6fz.centralus-01.azurewebsites.net/"));

    /// <summary>Enlace de invitación; lo abre la web.</summary>
    public Uri InvitationUrl(string code) => new(WebUrl, $"groups/join/?code={Uri.EscapeDataString(code)}");
}
