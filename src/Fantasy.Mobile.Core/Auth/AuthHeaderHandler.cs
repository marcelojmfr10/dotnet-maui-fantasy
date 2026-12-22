using System.Net;
using System.Net.Http.Headers;

namespace Fantasy.Mobile.Core.Auth;

/// <summary>Añade el token a cada petición y cierra la sesión si el API lo rechaza.</summary>
public sealed class AuthHeaderHandler(Session session) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = session.Token;
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (token is not null && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            session.Expire(token);
        }

        return response;
    }
}
