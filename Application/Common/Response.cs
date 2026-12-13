namespace Application.Common;

/// <summary>
/// Envelope for every successful API response: <c>{ "success": true, "data": ..., "message": null }</c>.
/// Errors are returned as RFC 9457 ProblemDetails instead.
/// </summary>
public class Response<T>
{
    public bool Success { get; init; } = true;
    public T? Data { get; init; }
    public string? Message { get; init; }

    public static Response<T> Ok(T data, string? message = null) => new() { Data = data, Message = message };
}
