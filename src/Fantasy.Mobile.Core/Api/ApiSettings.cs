namespace Fantasy.Mobile.Core.Api;

public sealed record ApiSettings(Uri BaseUrl)
{
    /// <summary>Backend local visto desde el emulador (perfil <c>http</c>).</summary>
    public static ApiSettings Emulator { get; } = new(new Uri("http://10.0.2.2:5202/"));

    public static ApiSettings Production { get; } =
        new(new Uri("https://mundialbackend-gzeee5bcf0agd7h5.centralus-01.azurewebsites.net/"));
}
