using System.Diagnostics.CodeAnalysis;

namespace Fantasy.Mobile.Core.Api;

public enum ApiErrorKind
{
    /// <summary>Sin conexión o sin respuesta a tiempo.</summary>
    Network,
    Unauthorized,
    Forbidden,
    NotFound,
    /// <summary>El API rechazó los datos (400).</summary>
    Rejected,
    Server
}

/// <param name="Message">Texto ya traducido, listo para mostrar.</param>
/// <param name="Code">Código del API (<c>ERR006</c>...), si lo envió.</param>
public sealed record ApiError(ApiErrorKind Kind, string Message, string? Code = null);

public class ApiResult
{
    protected ApiResult(ApiError? error) => Error = error;

    [MemberNotNullWhen(false, nameof(Error))]
    public virtual bool IsSuccess => Error is null;

    public ApiError? Error { get; }

    public static ApiResult Success { get; } = new(null);

    public static ApiResult Failure(ApiError error) => new(error);
}

public sealed class ApiResult<T> : ApiResult
{
    private ApiResult(T? value, ApiError? error) : base(error) => Value = value;

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public override bool IsSuccess => Error is null;

    public new ApiError? Error => base.Error;

    public T? Value { get; }

    public static ApiResult<T> Ok(T value) => new(value, null);

    public static new ApiResult<T> Failure(ApiError error) => new(default, error);
}
