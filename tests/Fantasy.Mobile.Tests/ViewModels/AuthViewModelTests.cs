using System.Net;
using System.Text.Json;
using Fantasy.Mobile.Core.Auth;
using Fantasy.Mobile.Core.Models;
using Fantasy.Mobile.Core.Services;
using Fantasy.Mobile.Core.ViewModels.Auth;
using Fantasy.Mobile.Tests.Auth;

namespace Fantasy.Mobile.Tests.ViewModels;

[TestClass]
public class AuthViewModelTests
{
    private const string LoginUrl = "POST api/accounts/Login";
    private const string CreateUrl = "POST api/accounts/CreateUser";

    private readonly FakeApi _api = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly Session _session = new(new FakeTokenStore(), TimeProvider.System);
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup() => _culture = new CultureScope("es");

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    public async Task Login_StartsSession_AndForgetsPassword()
    {
        var token = TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1));
        _api.On(LoginUrl, JsonSerializer.Serialize(new { token }));
        var login = CreateLogin();

        await login.LoginCommand.ExecuteAsync(null);

        Assert.AreEqual(token, _session.Token);
        Assert.AreEqual(string.Empty, login.Password);
        Assert.IsFalse(login.HasError);
        Assert.IsFalse(login.IsBusy);
        Assert.AreEqual("""{"email":"ana@test.com","password":"Clave123*"}""", _api.Handler.Bodies[0]);
    }

    [TestMethod]
    [DataRow("ERR006", false)]
    [DataRow("ERR007", false)]
    [DataRow("ERR008", true)]
    public async Task Login_Rejected_OffersResendOnlyIfUnconfirmed(string code, bool canResend)
    {
        _api.On(LoginUrl, code, HttpStatusCode.BadRequest);
        var login = CreateLogin();

        await login.LoginCommand.ExecuteAsync(null);

        Assert.IsTrue(login.HasError);
        Assert.AreEqual(canResend, login.CanResend);
        Assert.IsFalse(_session.IsAuthenticated);
    }

    [TestMethod]
    [DataRow("", "x")]
    [DataRow("no-es-correo", "x")]
    [DataRow("ana@test.com", "")]
    public async Task Login_InvalidInput_DoesNotCallApi(string email, string password)
    {
        var login = CreateLogin();
        login.Email = email;
        login.Password = password;

        await login.LoginCommand.ExecuteAsync(null);

        Assert.IsTrue(login.HasError);
        Assert.AreEqual(0, _api.Handler.Requests.Count);
    }

    [TestMethod]
    public async Task Login_CarriesEmailToRecovery()
    {
        await CreateLogin().RecoverPasswordCommand.ExecuteAsync(null);

        Assert.AreEqual(Routes.RecoverPassword, _navigation.Visited.Single());
        Assert.AreEqual("ana@test.com", _navigation.LastParameters!["Email"]);
    }

    [TestMethod]
    public async Task Register_SendsUser_AndReturnsToLogin()
    {
        _api.On(CreateUrl, status: HttpStatusCode.NoContent);
        var register = CreateRegister();

        await register.RegisterCommand.ExecuteAsync(null);

        Assert.IsNull(register.ErrorMessage);
        using var body = JsonDocument.Parse(_api.Handler.Bodies[0]);
        Assert.AreEqual("ana@test.com", body.RootElement.GetProperty("userName").GetString());
        Assert.AreEqual((int)UserType.User, body.RootElement.GetProperty("userType").GetInt32());
        Assert.AreEqual(5, body.RootElement.GetProperty("countryId").GetInt32());
        Assert.AreEqual("es", body.RootElement.GetProperty("language").GetString());
        Assert.AreEqual(1, _dialogs.Alerts.Count);
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    public async Task Register_DuplicateEmail_StaysOnPage()
    {
        _api.On(CreateUrl, """{"code":"DuplicateUserName","description":"x"}""", HttpStatusCode.BadRequest);
        var register = CreateRegister();

        await register.RegisterCommand.ExecuteAsync(null);

        Assert.AreEqual("El correo que ingresaste ya existe", register.ErrorMessage);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task Register_WithoutCountry_Fails()
    {
        var register = CreateRegister();
        register.Country = null;

        await register.RegisterCommand.ExecuteAsync(null);

        Assert.AreEqual("El campo País es obligatorio", register.ErrorMessage);
        Assert.AreEqual(0, _api.Handler.Requests.Count);
    }

    [TestMethod]
    [DataRow("Clave123*", "Clave123*", true)]
    [DataRow("Clave123*", "Clave123", false)]
    [DataRow("Cla123*", "Cla123*", false)]
    [DataRow("clave123*", "clave123*", false)]
    [DataRow("CLAVE123*", "CLAVE123*", false)]
    [DataRow("ClaveAbc*", "ClaveAbc*", false)]
    [DataRow("Clave1234", "Clave1234", false)]
    [DataRow("Clave123*Clave123*Cl1", "Clave123*Clave123*Cl1", false)]
    public void PasswordRules_MatchBackend(string password, string confirmation, bool valid) =>
        Assert.AreEqual(valid, InputRules.NewPassword(password, confirmation) is null);

    [TestMethod]
    public async Task Countries_CanBeRetriedAfterFailure()
    {
        var register = CreateRegister();
        await register.LoadCountriesCommand.ExecuteAsync(null);
        Assert.IsTrue(register.CanRetryCountries);

        _api.On("GET api/countries/combo", """[{"id":5,"name":"Bolivia"}]""");
        await register.LoadCountriesCommand.ExecuteAsync(null);

        Assert.IsFalse(register.CanRetryCountries);
        Assert.IsFalse(register.HasError);
        Assert.AreEqual("Bolivia", register.Countries.Single().Name);
    }

    [TestMethod]
    public async Task Recover_UnknownEmail_IsExplained()
    {
        var recover = new RecoverPasswordViewModel(_api.Client, _navigation, _dialogs) { Email = "ana@test.com" };

        await recover.SendCommand.ExecuteAsync(null);

        Assert.AreEqual("No hay ninguna cuenta con ese correo.", recover.ErrorMessage);
        Assert.AreEqual(0, _navigation.Backs);
    }

    [TestMethod]
    public async Task Resend_ConfirmsAndGoesBack()
    {
        _api.On("POST api/accounts/ResendToken", status: HttpStatusCode.NoContent);
        var resend = new ResendConfirmationViewModel(_api.Client, _navigation, _dialogs) { Email = " ana@test.com " };

        await resend.SendCommand.ExecuteAsync(null);

        Assert.AreEqual("""{"email":"ana@test.com","language":"es"}""", _api.Handler.Bodies[0]);
        Assert.AreEqual(1, _dialogs.Alerts.Count);
        Assert.AreEqual(1, _navigation.Backs);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task Logout_OnlyIfConfirmed(bool confirmed)
    {
        await _session.SignInAsync(TestTokens.Create(DateTimeOffset.UtcNow.AddDays(1)));
        _dialogs.Answer = confirmed;

        await new ProfileViewModel(_session, _navigation, _dialogs).LogoutCommand.ExecuteAsync(null);

        Assert.AreEqual(!confirmed, _session.IsAuthenticated);
    }

    private LoginViewModel CreateLogin() =>
        new(_api.Client, _session, _navigation) { Email = "ana@test.com", Password = "Clave123*" };

    private RegisterViewModel CreateRegister() => new(_api.Client, _navigation, _dialogs)
    {
        FirstName = "Ana",
        LastName = "Muñoz",
        PhoneNumber = "70000000",
        Email = "ana@test.com",
        Password = "Clave123*",
        PasswordConfirm = "Clave123*",
        Country = new Country { Id = 5, Name = "Bolivia" }
    };
}
