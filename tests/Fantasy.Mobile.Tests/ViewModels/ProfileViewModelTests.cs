using System.Net;
using System.Text.Json;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Auth;
using Fantasy.Mobile.Tests.Auth;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class ProfileViewModelTests
{
    private const string UserUrl = "GET api/accounts";
    private const string CountriesUrl = "GET api/countries/combo";
    private const string SaveUrl = "PUT api/accounts";
    private const string PasswordUrl = "POST api/accounts/changePassword";

    private readonly FakeApi _api = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly FakePhotoPicker _photos = new();
    private readonly Session _session = new(new FakeTokenStore(), TimeProvider.System);
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup()
    {
        _culture = new CultureScope("es");
        _api.On(UserUrl, """{"firstName":"Luis","lastName":"Paz","phoneNumber":"555","photo":"https://fotos/1.jpg","countryId":2}""")
            .On(CountriesUrl, """[{"id":1,"name":"Perú"},{"id":2,"name":"Chile"}]""")
            .On(SaveUrl, JsonSerializer.Serialize(new { token = TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1)) }));
    }

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    public async Task Edit_Save_SendsChanges_AndRenewsSession()
    {
        var edit = await OpenAsync();
        Assert.AreEqual("Chile", edit.Country?.Name);
        edit.FirstName = " Ana ";
        edit.PhoneNumber = " ";
        edit.Country = edit.Countries[0];

        await edit.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual(
            """{"firstName":"Ana","lastName":"Paz","phoneNumber":null,"photo":null,"countryId":1,"country":{"id":1,"name":"Per\u00FA"}}""",
            _api.Handler.Bodies[^1]);
        Assert.AreEqual("Ana Muñoz", new ProfileViewModel(_session, _navigation, _dialogs).FullName, "Los datos salen del token nuevo");
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    public async Task Edit_NewPhoto_IsSentAsBase64()
    {
        var edit = await OpenAsync();
        _photos.Pick = () => [1, 2, 3];
        await edit.PickPhotoCommand.ExecuteAsync(null);
        _photos.Pick = () => null;
        await edit.PickPhotoCommand.ExecuteAsync(null);

        await edit.SaveCommand.ExecuteAsync(null);

        StringAssert.Contains(_api.Handler.Bodies[^1], "\"photo\":\"AQID\"");
    }

    [TestMethod]
    public async Task Edit_ReturningFromPhotoPicker_KeepsTypedText()
    {
        var edit = await OpenAsync();
        edit.FirstName = "Otro";

        await edit.OnAppearingAsync();

        Assert.AreEqual("Otro", edit.FirstName);
    }

    [TestMethod]
    [DataRow("", "Paz")]
    [DataRow("Luis", " ")]
    public async Task Edit_MissingName_IsNotSent(string first, string last)
    {
        var edit = await OpenAsync();
        edit.FirstName = first;
        edit.LastName = last;

        await edit.SaveCommand.ExecuteAsync(null);

        Assert.IsTrue(edit.HasError);
        Assert.IsFalse(_api.Handler.Requests.Exists(x => x.Method == HttpMethod.Put));
    }

    [TestMethod]
    [DataRow(UserUrl)]
    [DataRow(CountriesUrl)]
    public async Task Edit_LoadFailed_CannotSave_AndCanRetry(string failing)
    {
        _api.On(failing, "", HttpStatusCode.InternalServerError);
        var edit = await OpenAsync();
        await edit.SaveCommand.ExecuteAsync(null);

        Assert.IsTrue(edit.LoadFailed);
        Assert.IsFalse(_api.Handler.Requests.Exists(x => x.Method == HttpMethod.Put));

        _api.On(UserUrl, """{"firstName":"Luis","lastName":"Paz","countryId":2}""").On(CountriesUrl, """[{"id":2,"name":"Chile"}]""");
        await edit.LoadCommand.ExecuteAsync(null);

        Assert.IsFalse(edit.LoadFailed);
        Assert.IsFalse(edit.HasError);
        Assert.AreEqual("Luis", edit.FirstName);
    }

    [TestMethod]
    public async Task Edit_Rejected_KeepsSessionAndStaysOpen()
    {
        _api.On(SaveUrl, "No se pudo", HttpStatusCode.BadRequest);
        var edit = await OpenAsync();

        await edit.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("No se pudo", edit.ErrorMessage);
        Assert.IsFalse(_session.IsAuthenticated);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task ChangePassword_Ok_ConfirmsAndForgetsIt()
    {
        _api.On(PasswordUrl, "", HttpStatusCode.NoContent);
        var change = CreateChange("Nueva123*", "Nueva123*");

        await change.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("""{"currentPassword":"Clave123*","newPassword":"Nueva123*","confirm":"Nueva123*"}""", _api.Handler.Bodies[^1]);
        Assert.AreEqual(1, _dialogs.Alerts.Count);
        Assert.AreEqual(1, _navigation.Backs);
        Assert.AreEqual(string.Empty, change.CurrentPassword + change.NewPassword + change.PasswordConfirm);
    }

    [TestMethod]
    public async Task ChangePassword_WrongCurrent_IsTranslated()
    {
        _api.On(PasswordUrl, "Incorrect password.", HttpStatusCode.BadRequest);
        var change = CreateChange("Nueva123*", "Nueva123*");

        await change.SaveCommand.ExecuteAsync(null);

        Assert.AreEqual("La contraseña actual no es correcta.", change.ErrorMessage);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    [DataRow("corta", "corta")]
    [DataRow("Nueva123*", "Otra1234*")]
    public async Task ChangePassword_Invalid_IsNotSent(string password, string confirm)
    {
        var change = CreateChange(password, confirm);

        await change.SaveCommand.ExecuteAsync(null);

        Assert.IsTrue(change.HasError);
        Assert.AreEqual(0, _api.Handler.Requests.Count);
    }

    private async Task<EditProfileViewModel> OpenAsync()
    {
        var edit = new EditProfileViewModel(_api.Client, _session, _navigation, _photos);
        await edit.OnAppearingAsync();
        return edit;
    }

    private ChangePasswordViewModel CreateChange(string password, string confirm) =>
        new(_api.Client, _navigation, _dialogs) { CurrentPassword = "Clave123*", NewPassword = password, PasswordConfirm = confirm };
}
