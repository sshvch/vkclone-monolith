using System.Security.Claims;
using Shared.Errors;

namespace Shared.Security;

// Удобные расширения для чтения данных пользователя из ClaimsPrincipal.
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Id текущего пользователя из проверенного JWT.
    /// Отсутствие claim'а — ошибка авторизации, а не повод возвращать null.
    /// </summary>
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedException("В токене отсутствует идентификатор пользователя");
}
