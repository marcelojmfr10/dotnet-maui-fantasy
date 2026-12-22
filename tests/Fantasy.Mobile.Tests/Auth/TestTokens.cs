using System.Buffers.Text;
using System.Text;
using System.Text.Json;

namespace Fantasy.Mobile.Tests.Auth;

public static class TestTokens
{
    public static string Create(DateTimeOffset expiration, string role = "User", string email = "ana@test.com",
        string nameClaim = "unique_name", string roleClaim = "role") => Encode(new Dictionary<string, object>
        {
            [nameClaim] = email,
            [roleClaim] = role,
            ["FirstName"] = "Ana",
            ["LastName"] = "Muñoz",
            ["Photo"] = "",
            ["exp"] = expiration.ToUnixTimeSeconds()
        });

    public static string Encode(object payload) =>
        $"e30.{Base64Url.EncodeToString(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)))}.firma";
}
