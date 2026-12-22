using System.Buffers.Text;
using System.Text.Json;
using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Core.Auth;

/// <summary>
/// Usuario según los claims del token. Solo sirve para la interfaz: la firma no se valida aquí,
/// los permisos los decide el API.
/// </summary>
public sealed record AuthUser(string Email, string FirstName, string LastName, string? Photo, UserType UserType, DateTimeOffset Expiration)
{
    private const string LongClaimPrefix = "http://schemas.";

    public string FullName => $"{FirstName} {LastName}";

    public bool IsAdmin => UserType == UserType.Admin;

    public static AuthUser? FromToken(string? token)
    {
        var parts = token?.Split('.');
        if (parts is not { Length: 3 })
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1]));
            var claims = document.RootElement;
            var email = Get(claims, "unique_name", "/name");
            if (email is null || !claims.TryGetProperty("exp", out var expiration))
            {
                return null;
            }

            var photo = Get(claims, "Photo");
            return new AuthUser(
                email,
                Get(claims, "FirstName") ?? string.Empty,
                Get(claims, "LastName") ?? string.Empty,
                string.IsNullOrEmpty(photo) ? null : photo,
                Get(claims, "role", "/role") == nameof(UserType.Admin) ? UserType.Admin : UserType.User,
                DateTimeOffset.FromUnixTimeSeconds(expiration.GetInt64()));
        }
        catch (Exception exception) when (exception is FormatException or JsonException or InvalidOperationException or ArgumentException)
        {
            return null;
        }
    }

    // .NET escribe los claims con nombre corto o con la URI completa, según su configuración.
    private static string? Get(JsonElement claims, string name, string? longSuffix = null)
    {
        foreach (var claim in claims.EnumerateObject())
        {
            if (claim.Value.ValueKind == JsonValueKind.String &&
                (claim.Name == name ||
                 (longSuffix is not null && claim.Name.StartsWith(LongClaimPrefix) && claim.Name.EndsWith(longSuffix))))
            {
                return claim.Value.GetString();
            }
        }

        return null;
    }
}
