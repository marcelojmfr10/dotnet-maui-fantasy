using System.Net;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Models;

namespace Fantasy.Mobile.Tests.Api;

[TestClass]
public class ApiClientTests
{
    private static ApiClient Create(FakeHttpHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("http://test/") });

    [TestMethod]
    public async Task Get_ReadsCamelCaseJson()
    {
        var handler = FakeHttpHandler.Returning(HttpStatusCode.OK, """[{"id":7,"name":"Amigos","membersCount":3}]""");

        var result = await Create(handler).GetAsync<List<Group>>("api/groups/paginated");

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("Amigos", result.Value[0].Name);
        Assert.AreEqual(3, result.Value[0].MembersCount);
        Assert.AreEqual("http://test/api/groups/paginated", handler.Requests[0].RequestUri!.ToString());
    }

    [TestMethod]
    public async Task Post_SendsBody_AndAcceptsNoContent()
    {
        var handler = FakeHttpHandler.Returning(HttpStatusCode.NoContent);

        var result = await Create(handler).PostAsync("api/x", new { Code = "ABC123" });

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("""{"code":"ABC123"}""", handler.Bodies[0]);
    }

    [TestMethod]
    public async Task NoConnection_ReturnsNetworkError()
    {
        var result = await Create(new(_ => throw new HttpRequestException())).GetAsync<int>("api/x");

        Assert.AreEqual(ApiErrorKind.Network, result.Error!.Kind);
    }

    [TestMethod]
    public async Task Timeout_ReturnsNetworkError()
    {
        var result = await Create(new(_ => throw new TaskCanceledException())).GetAsync("api/x");

        Assert.AreEqual(ApiErrorKind.Network, result.Error!.Kind);
    }

    [TestMethod]
    public async Task CallerCancellation_Throws()
    {
        var api = Create(FakeHttpHandler.Returning(HttpStatusCode.OK));

        await Assert.ThrowsExceptionAsync<TaskCanceledException>(() => api.GetAsync("api/x", new CancellationToken(true)));
    }

    [TestMethod]
    public async Task InvalidJson_ReturnsError()
    {
        var result = await Create(FakeHttpHandler.Returning(HttpStatusCode.OK, "<html>")).GetAsync<Group>("api/x");

        Assert.AreEqual(ApiErrorKind.Server, result.Error!.Kind);
    }
}
