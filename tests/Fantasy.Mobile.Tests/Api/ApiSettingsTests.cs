using Fantasy.Mobile.Core.Api;

namespace Fantasy.Mobile.Tests.Api;

[TestClass]
public class ApiSettingsTests
{
    [TestMethod]
    public void Production_UsesHttps() =>
        Assert.AreEqual(Uri.UriSchemeHttps, ApiSettings.Production.BaseUrl.Scheme);

    [TestMethod]
    public void BaseUrls_EndWithSlash_SoRelativePathsResolve()
    {
        Assert.AreEqual("/api/groups", new Uri(ApiSettings.Emulator.BaseUrl, "api/groups").AbsolutePath);
        Assert.AreEqual("/api/groups", new Uri(ApiSettings.Production.BaseUrl, "api/groups").AbsolutePath);
    }
}
