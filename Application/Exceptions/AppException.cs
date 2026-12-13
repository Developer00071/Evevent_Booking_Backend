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

/// <summary>Authentication failed: missing, invalid or expired credentials (HTTP 401).</summary>
public sealed class UnauthorizedException(string message) : AppException(message);

/// <summary>The user is authenticated but not allowed to access the resource (HTTP 403).</summary>
public sealed class ForbiddenException(string message = "You do not have access to this resource.") : AppException(message);
