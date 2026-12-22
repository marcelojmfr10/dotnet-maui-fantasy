using Fantasy.Mobile.Core.Auth;

namespace Fantasy.Mobile.Tests.Auth;

[TestClass]
public class AuthUserTests
{
    private static readonly DateTimeOffset Expiration = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [TestMethod]
    [DataRow("unique_name", "role")]
    [DataRow("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name", "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")]
    public void ReadsClaims(string nameClaim, string roleClaim)
    {
        var user = AuthUser.FromToken(TestTokens.Create(Expiration, "Admin", nameClaim: nameClaim, roleClaim: roleClaim))!;

        Assert.AreEqual("ana@test.com", user.Email);
        Assert.AreEqual("Ana Muñoz", user.FullName);
        Assert.IsTrue(user.IsAdmin);
        Assert.IsNull(user.Photo);
        Assert.AreEqual(Expiration, user.Expiration);
    }

    [TestMethod]
    public void UnknownRole_IsNotAdmin() =>
        Assert.IsFalse(AuthUser.FromToken(TestTokens.Create(Expiration, "Otro"))!.IsAdmin);

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("abc")]
    [DataRow("a.%%%.c")]
    [DataRow("a.YWJj.c")]
    [DataRow("a.W10.c")]
    [DataRow("a.e30.c")]
    public void InvalidToken_ReturnsNull(string? token) => Assert.IsNull(AuthUser.FromToken(token));
}
