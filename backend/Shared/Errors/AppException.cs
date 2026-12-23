using Microsoft.AspNetCore.Http;

namespace Shared.Errors;

/// <summary>
/// Ожидаемая ошибка приложения. Сервисы кидают такие исключения,
/// а middleware превращает их в ProblemDetails с нужным HTTP-статусом.
/// </summary>
public abstract class AppException : Exception
{
    // Запоминает текст ошибки и HTTP-статус, который нужно вернуть клиенту.
    protected AppException(string message, int statusCode) : base(message)
    {
        StatusCode = statusCode;
    }

    // HTTP-статус, соответствующий ошибке.
    public int StatusCode { get; }
}

// Ошибка валидации входных данных (400).
public sealed class ValidationException(string message)
    : AppException(message, StatusCodes.Status400BadRequest);

// Ошибка авторизации: пользователь не вошёл или токен неверный (401).
public sealed class UnauthorizedException(string message)
    : AppException(message, StatusCodes.Status401Unauthorized);

// Ошибка доступа: пользователь известен, но прав не хватает (403).
public sealed class ForbiddenException(string message)
    : AppException(message, StatusCodes.Status403Forbidden);

// Запрошенный ресурс не найден (404).
public sealed class NotFoundException(string message)
    : AppException(message, StatusCodes.Status404NotFound);

// Конфликт состояния, например дубликат email (409).
public sealed class ConflictException(string message)
    : AppException(message, StatusCodes.Status409Conflict);
