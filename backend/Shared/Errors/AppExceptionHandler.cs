using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Shared.Errors;

/// <summary>
/// Глобальный обработчик доменных исключений: контроллеры и сервисы
/// не занимаются формированием HTTP-ответов с ошибками.
/// </summary>
public sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    public static string TitleFor(int statusCode) => statusCode switch
    {
        400 => "Ошибка запроса",
        401 => "Не авторизован",
        403 => "Доступ запрещён",
        404 => "Не найдено",
        409 => "Конфликт",
        >= 500 => "Внутренняя ошибка сервера",
        _ => "Ошибка запроса"
    };

    public static IActionResult InvalidModel(ActionContext context)
    {
        var errors = context.ModelState.Values.SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Некорректное значение" : e.ErrorMessage)
            .Distinct().DefaultIfEmpty("Некорректный запрос");
        return new BadRequestObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Ошибка валидации",
            Detail = string.Join("; ", errors),
            Instance = context.HttpContext.Request.Path
        });
    }

    // Пробует превратить исключение в ProblemDetails; возвращает true, если обработал.
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not AppException appException)
        {
            // Неожиданную ошибку не маскируем: её обработает стандартный
            // механизм ASP.NET Core (ProblemDetails 500 или страница разработчика).
            return false;
        }

        // Логируем ожидаемую ошибку без стектрейса: это не сбой сервера.
        logger.LogInformation(
            "Запрос {Method} {Path} завершился ошибкой {StatusCode}: {Message}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            appException.StatusCode,
            appException.Message);

        httpContext.Response.StatusCode = appException.StatusCode;
        httpContext.Response.ContentType = "application/problem+json";

        // Формируем ответ в едином формате ProblemDetails.
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = appException.StatusCode,
            Title = TitleFor(appException.StatusCode),
            Detail = appException.Message,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
