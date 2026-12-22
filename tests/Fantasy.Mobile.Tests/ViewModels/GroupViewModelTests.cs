using System.Net;
using System.Text.Json;
using Fantasy.Mobile.Core.Api;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Groups;
using Fantasy.Mobile.Tests.Auth;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class GroupViewModelTests
{
    private const string Amigos = """
        {"id":4,"name":"Amigos","adminId":"u1","admin":{"email":"Ana@test.com"},"tournamentId":9,"code":"AB12CD","image":"http://x/a.jpg","isActive":true,"remarks":"Premio"}
        """;

    private const string SaveUrl = "api/groups/full";

    private readonly FakeApi _api = new();
    private readonly FakeRealtime _realtime = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakeShare _share = new();
    private readonly FakePhotoPicker _photos = new();
    private readonly Session _session = new(new FakeTokenStore(), TimeProvider.System);
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup() => _culture = new CultureScope("es");

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    [DataRow("ab12cd", "AB12CD")]
    [DataRow("  AB12CD ", "AB12CD")]
    [DataRow("https://web/groups/join/?code=AB12CD", "AB12CD")]
    [DataRow("Únete a mi grupo X con el código AB12CD: https://web/groups/join/?code=AB12CD", "AB12CD")]
    [DataRow("AB12", null)]
    [DataRow("AB-2CD", null)]
    [DataRow("https://web/?code=AB12CD7", null)]
    [DataRow("", null)]
    public void ReadCode_AcceptsCodeOrLink(string input, string? expected) =>
        Assert.AreEqual(expected, GroupInvitation.ReadCode(input));

    [TestMethod]
    public async Task Join_SendsCode_AndGoesBack()
    {
        _api.On("POST api/userGroups/join", "{}");
        var join = new JoinGroupViewModel(_api.Client, _navigation, _dialogs) { Code = "ab12cd" };

        await join.JoinCommand.ExecuteAsync(null);

        Assert.AreEqual("""{"code":"AB12CD"}""", _api.Handler.Bodies[0]);
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    [DataRow("ERR003", "Ya perteneces a este grupo.")]
    [DataRow("ERR017", "El código del grupo no es válido")]
    public async Task Join_Rejected_ExplainsWhy(string code, string message)
    {
        _api.On("POST api/userGroups/join", code, HttpStatusCode.BadRequest);
        var join = new JoinGroupViewModel(_api.Client, _navigation, _dialogs) { Code = "ab12cd" };

        await join.JoinCommand.ExecuteAsync(null);

        Assert.AreEqual(message, join.ErrorMessage);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    [DataRow("ana@test.com", "User", true)]
    [DataRow("otro@test.com", "User", false)]
    [DataRow("otro@test.com", "Admin", true)]
    public async Task Details_OnlyAdministratorsManage(string email, string role, bool canManage)
    {
        await _session.SignInAsync(TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1), role, email));
        var details = await OpenDetailsAsync(Amigos);

        Assert.AreEqual(canManage, details.CanManage);
        Assert.AreEqual(canManage, details.CanManageMembers);
        Assert.IsTrue(details.CanShare);
    }

    [TestMethod]
    public async Task Details_InactiveGroup_OnlyAllowsEditing()
    {
        await _session.SignInAsync(TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1)));
        var details = await OpenDetailsAsync(Amigos.Replace("\"isActive\":true", "\"isActive\":false"));

        Assert.IsTrue(details.CanManage);
        Assert.IsFalse(details.CanManageMembers);
        Assert.IsFalse(details.CanShare);
    }

    [TestMethod]
    public async Task Details_SharesInvitationThatCanBePasted()
    {
        var details = await OpenDetailsAsync(Amigos);

        await details.ShareCommand.ExecuteAsync(null);

        StringAssert.Contains(_share.Shared.Single(), "Amigos");
        Assert.AreEqual("AB12CD", GroupInvitation.ReadCode(_share.Shared[0]));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Create_SendsGroup_AndOffersSharing(bool shares)
    {
        _api.On("GET api/tournaments/combo", """[{"id":9,"name":"Mundial"}]""").On($"POST {SaveUrl}", Amigos);
        _dialogs.Answer = shares;
        _photos.Pick = () => [1, 2, 3];
        var form = CreateForm();
        await form.OnAppearingAsync();
        form.Name = " Amigos ";
        form.Tournament = form.Tournaments.Single();
        await form.PickImageCommand.ExecuteAsync(null);

        await form.SaveCommand.ExecuteAsync(null);

        Assert.IsNull(form.ErrorMessage);
        using var body = JsonDocument.Parse(_api.Handler.Bodies[^1]);
        Assert.AreEqual("Amigos", body.RootElement.GetProperty("name").GetString());
        Assert.AreEqual(9, body.RootElement.GetProperty("tournamentId").GetInt32());
        Assert.AreEqual("AQID", body.RootElement.GetProperty("image").GetString());
        Assert.AreEqual(1, _navigation.Backs);
        Assert.AreEqual(shares ? 1 : 0, _share.Shared.Count);
    }

    [TestMethod]
    public async Task Create_WithoutTournament_Fails()
    {
        _api.On("GET api/tournaments/combo", "[]");
        var form = CreateForm();
        await form.OnAppearingAsync();
        form.Name = "Amigos";

        await form.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("El campo Torneo es obligatorio", form.ErrorMessage);
        Assert.AreEqual(1, _api.Handler.Requests.Count);
    }

    [TestMethod]
    public async Task Edit_KeepsImageAndTournament_AndDoesNotReloadWhileEditing()
    {
        _api.On("GET api/groups/4", Amigos).On($"PUT {SaveUrl}", Amigos);
        var form = CreateForm();
        form.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });
        await form.OnAppearingAsync();
        form.Name = "Colegas";
        form.IsActive = false;
        await form.OnAppearingAsync();

        await form.SaveCommand.ExecuteAsync(null);

        using var body = JsonDocument.Parse(_api.Handler.Bodies[^1]);
        Assert.AreEqual("Colegas", body.RootElement.GetProperty("name").GetString());
        Assert.AreEqual("AB12CD", body.RootElement.GetProperty("code").GetString());
        Assert.AreEqual(9, body.RootElement.GetProperty("tournamentId").GetInt32());
        Assert.AreEqual(JsonValueKind.Null, body.RootElement.GetProperty("image").ValueKind);
        Assert.IsFalse(body.RootElement.GetProperty("isActive").GetBoolean());
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    public async Task PickImage_CancelKeepsPrevious_AndInvalidIsExplained()
    {
        var form = CreateForm();
        _photos.Pick = () => [1];
        await form.PickImageCommand.ExecuteAsync(null);
        _photos.Pick = () => null;
        await form.PickImageCommand.ExecuteAsync(null);
        CollectionAssert.AreEqual(new byte[] { 1 }, form.NewImage);

        _photos.Pick = () => throw new InvalidPhotoException();
        await form.PickImageCommand.ExecuteAsync(null);

        Assert.IsTrue(form.HasError);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.OK, true)]
    [DataRow(HttpStatusCode.Forbidden, false)]
    public async Task Members_ToggleOnlyChangesIfApiAccepts(HttpStatusCode status, bool isActive)
    {
        _api.On("GET api/userGroups/paginated?id=4&page=1&recordsNumber=20",
                """[{"id":7,"userId":"u2","groupId":4,"isActive":false,"user":{"firstName":"Luis","lastName":"Paz"}}]""")
            .On("PUT api/userGroups/full", "{}", status);
        var members = new GroupMembersViewModel(_api.Client, _realtime);
        members.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });
        await members.OnAppearingAsync();

        await members.Items[0].ToggleCommand.ExecuteAsync(null);

        Assert.AreEqual("""{"id":7,"userId":"u2","groupId":4,"isActive":true}""", _api.Handler.Bodies[^1]);
        Assert.AreEqual(isActive, members.Items[0].IsActive);
        Assert.AreEqual(!isActive, members.HasError);
    }

    private GroupFormViewModel CreateForm() =>
        new(_api.Client, ApiSettings.Production, _navigation, _dialogs, _share, _photos);

    private async Task<GroupDetailsViewModel> OpenDetailsAsync(string group)
    {
        _api.On("GET api/groups/4", group);
        var details = new GroupDetailsViewModel(_api.Client, _realtime, _session, ApiSettings.Production, _navigation, _share);
        details.Receive(new Dictionary<string, object> { [Routes.GroupId] = 4 });
        await details.OnAppearingAsync();
        return details;
    }
}
