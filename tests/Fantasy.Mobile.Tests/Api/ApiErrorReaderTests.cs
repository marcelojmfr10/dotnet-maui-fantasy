using System.Net;
using Fantasy.Mobile.Core.Api;

namespace Fantasy.Mobile.Tests.Api;

[TestClass]
public class ApiErrorReaderTests
{
    private CultureScope _culture = null!;

    [TestInitialize]
    public void Setup() => _culture = new CultureScope("es");

    [TestCleanup]
    public void Cleanup() => _culture.Dispose();

    [TestMethod]
    [DataRow("ERR006")]
    [DataRow("\"ERR006\"")]
    public void Code_IsTranslated(string body)
    {
        var error = ApiErrorReader.Read(HttpStatusCode.BadRequest, body);

        Assert.AreEqual(ApiErrorKind.Rejected, error.Kind);
        Assert.AreEqual("ERR006", error.Code);
        Assert.AreEqual("Email o contraseña incorrectos", error.Message);
    }

    [TestMethod]
    public void Code_FollowsDeviceLanguage()
    {
        var spanish = ApiErrorReader.Read(HttpStatusCode.BadRequest, "ERR018").Message;
        using var _ = new CultureScope("en");

        Assert.AreNotEqual(spanish, ApiErrorReader.Read(HttpStatusCode.BadRequest, "ERR018").Message);
    }

    [TestMethod]
    public void DuplicateUser_SaysEmailExists()
    {
        var error = ApiErrorReader.Read(HttpStatusCode.BadRequest,
            """{"code":"DuplicateUserName","description":"Username 'a@b.c' is already taken."}""");

        Assert.AreEqual("El correo que ingresaste ya existe", error.Message);
    }

    [TestMethod]
    public void ValidationProblem_ShowsFirstError()
    {
        var error = ApiErrorReader.Read(HttpStatusCode.BadRequest,
            """{"title":"One or more validation errors occurred.","errors":{"Code":["El campo Código es obligatorio"]}}""");

        Assert.AreEqual("El campo Código es obligatorio", error.Message);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.Unauthorized, ApiErrorKind.Unauthorized, "Tu sesión ha caducado. Vuelve a iniciar sesión.")]
    [DataRow(HttpStatusCode.Forbidden, ApiErrorKind.Forbidden, "No tienes permiso para hacer esta operación.")]
    [DataRow(HttpStatusCode.NotFound, ApiErrorKind.NotFound, "Registro no encontrado")]
    [DataRow(HttpStatusCode.BadRequest, ApiErrorKind.Rejected, "Ha ocurrido un error inesperado. Inténtalo más tarde.")]
    public void EmptyBody_UsesStatusMessage(HttpStatusCode status, ApiErrorKind kind, string message)
    {
        var error = ApiErrorReader.Read(status, "");

        Assert.AreEqual(kind, error.Kind);
        Assert.AreEqual(message, error.Message);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.InternalServerError, "SqlException: login failed for user sa")]
    [DataRow(HttpStatusCode.BadRequest, "<html>gateway</html>")]
    [DataRow(HttpStatusCode.BadRequest, "{roto")]
    public void ServerDetails_AreNotShown(HttpStatusCode status, string body) =>
        Assert.AreEqual("Ha ocurrido un error inesperado. Inténtalo más tarde.", ApiErrorReader.Read(status, body).Message);
}
