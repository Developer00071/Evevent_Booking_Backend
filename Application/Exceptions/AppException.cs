namespace Application.Exceptions;

/// <summary>
/// Base class for expected business errors. The API layer maps each subtype to an HTTP status code,
/// so the Application layer knows nothing about HTTP.
/// </summary>
public abstract class AppException(string message) : Exception(message);

/// <summary>The requested resource does not exist (HTTP 404).</summary>
public sealed class NotFoundException(string message) : AppException(message)
{
    public static NotFoundException For(string resource) => new($"{resource} not found.");
}

/// <summary>The request conflicts with the current state of the resource (HTTP 409).</summary>
public sealed class ConflictException(string message) : AppException(message);

/// <summary>The request is invalid from the business point of view (HTTP 400).</summary>
public sealed class BadRequestException(string message) : AppException(message);
