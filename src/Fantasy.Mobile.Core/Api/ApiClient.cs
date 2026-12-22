using System.Net.Http.Json;
using System.Text.Json;

namespace Fantasy.Mobile.Core.Api;

public interface IApiClient
{
    Task<ApiResult> GetAsync(string url, CancellationToken cancellationToken = default);

    Task<ApiResult<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default);

    Task<ApiResult> PostAsync(string url, object body, CancellationToken cancellationToken = default);

    Task<ApiResult<T>> PostAsync<T>(string url, object body, CancellationToken cancellationToken = default);

    Task<ApiResult> PutAsync(string url, object body, CancellationToken cancellationToken = default);

    Task<ApiResult<T>> PutAsync<T>(string url, object body, CancellationToken cancellationToken = default);
}

/// <summary>
/// Los fallos esperables (red, 4xx, 5xx) vuelven como <see cref="ApiError"/>, no como excepción.
/// Solo se lanza si quien llama cancela.
/// </summary>
public sealed class ApiClient(HttpClient httpClient) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<ApiResult> GetAsync(string url, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Get, url, null, cancellationToken);

    public Task<ApiResult<T>> GetAsync<T>(string url, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Get, url, null, cancellationToken);

    public Task<ApiResult> PostAsync(string url, object body, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, url, body, cancellationToken);

    public Task<ApiResult<T>> PostAsync<T>(string url, object body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Post, url, body, cancellationToken);

    public Task<ApiResult> PutAsync(string url, object body, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Put, url, body, cancellationToken);

    public Task<ApiResult<T>> PutAsync<T>(string url, object body, CancellationToken cancellationToken = default) =>
        SendAsync<T>(HttpMethod.Put, url, body, cancellationToken);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, object? body, CancellationToken cancellationToken)
    {
        var error = await ExecuteAsync(method, url, body, _ => Task.CompletedTask, cancellationToken);
        return error is null ? ApiResult.Success : ApiResult.Failure(error);
    }

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body, CancellationToken cancellationToken)
    {
        T? value = default;
        var error = await ExecuteAsync(method, url, body,
            async content => value = await content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken), cancellationToken);

        return error is not null ? ApiResult<T>.Failure(error)
            : value is null ? ApiResult<T>.Failure(ApiErrorReader.Unexpected())
            : ApiResult<T>.Ok(value);
    }

    private async Task<ApiError?> ExecuteAsync(HttpMethod method, string url, object? body,
        Func<HttpContent, Task> readAsync, CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
            }

            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return await ApiErrorReader.ReadAsync(response, cancellationToken);
            }

            await readAsync(response.Content);
            return null;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiErrorReader.NetworkError();
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException)
        {
            return ApiErrorReader.NetworkError();
        }
        catch (JsonException)
        {
            return ApiErrorReader.Unexpected();
        }
    }
}
