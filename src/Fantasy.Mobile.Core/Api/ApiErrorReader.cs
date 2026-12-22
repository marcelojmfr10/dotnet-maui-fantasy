using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Fantasy.Mobile.Core.Resources;

namespace Fantasy.Mobile.Core.Api;

/// <summary>Convierte una respuesta fallida del API en un error con texto traducido.</summary>
public static partial class ApiErrorReader
{
    private const int MaxServerTextLength = 200;

    public static ApiError NetworkError() => new(ApiErrorKind.Network, Localizer.Get("NetworkError"));

    public static ApiError Unexpected() => new(ApiErrorKind.Server, Localizer.Get("UnexpectedError"));

    public static async Task<ApiError> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken = default)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        return Read(response.StatusCode, body);
    }

    public static ApiError Read(HttpStatusCode status, string body)
    {
        var kind = status switch
        {
            HttpStatusCode.Unauthorized => ApiErrorKind.Unauthorized,
            HttpStatusCode.Forbidden => ApiErrorKind.Forbidden,
            HttpStatusCode.NotFound => ApiErrorKind.NotFound,
            >= HttpStatusCode.BadRequest and < HttpStatusCode.InternalServerError => ApiErrorKind.Rejected,
            _ => ApiErrorKind.Server
        };

        // De un 500 no se muestra nada: puede traer detalles internos.
        if (kind is ApiErrorKind.Rejected or ApiErrorKind.NotFound)
        {
            var text = ExtractText(body);
            if (text is not null && CodePattern().IsMatch(text) && Localizer.Find(text) is { } translated)
            {
                return new ApiError(kind, translated, text);
            }

            if (kind is ApiErrorKind.Rejected && text is not null)
            {
                return new ApiError(kind, text);
            }
        }

        return new ApiError(kind, Localizer.Get(kind switch
        {
            ApiErrorKind.Unauthorized => "SessionExpired",
            ApiErrorKind.Forbidden => "Forbidden",
            ApiErrorKind.NotFound => "ERR001",
            _ => "UnexpectedError"
        }));
    }

    // El API responde con texto plano, un IdentityError o un ProblemDetails de validación.
    private static string? ExtractText(string body)
    {
        body = body.Trim();
        if (body.Length == 0 || body[0] == '<')
        {
            return null;
        }

        var text = body[0] is '{' or '"' ? ExtractFromJson(body) : body;
        return string.IsNullOrWhiteSpace(text) || text.Length > MaxServerTextLength ? null : text;
    }

    private static string? ExtractFromJson(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.String)
            {
                return root.GetString();
            }

            if (GetString(root, "code") is "DuplicateUserName" or "DuplicateEmail")
            {
                return Localizer.Get("EmailAlreadyExists");
            }

            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                return errors.EnumerateObject()
                    .Where(x => x.Value.ValueKind == JsonValueKind.Array)
                    .SelectMany(x => x.Value.EnumerateArray())
                    .Where(x => x.ValueKind == JsonValueKind.String)
                    .Select(x => x.GetString())
                    .FirstOrDefault();
            }

            return GetString(root, "description");
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    [GeneratedRegex(@"^ERR\d{3}$")]
    private static partial Regex CodePattern();
}
