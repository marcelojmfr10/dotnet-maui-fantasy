using System.Text.Json;
using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Tests.Models;

[TestClass]
public class MatchTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [TestMethod]
    public void Date_IsUtc_AndSurvivesRoundTrip()
    {
        var match = JsonSerializer.Deserialize<Match>("""{"date":"2026-06-11T19:00:00"}""", Web)!;

        Assert.AreEqual(new DateTime(2026, 6, 11, 19, 0, 0, DateTimeKind.Utc), match.LocalDate.ToUniversalTime());
        StringAssert.Contains(JsonSerializer.Serialize(match, Web), "\"date\":\"2026-06-11T19:00:00\"");
    }
}
