using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Auth.DTOs.Auth;
using Auth.Services;
using Shared.Security;

namespace Auth.Controllers;

// HTTP-контроллер авторизации: регистрация, вход и текущий пользователь.
[ApiController]
[Route("api/auth")]
public class AuthControllers : ControllerBase
{
    private readonly AuthService _authService;

    // Получает сервис авторизации через DI.
    public AuthControllers(AuthService authService)
    {
        _authService = authService;
    }

    // Текущий пользователь
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        // Id берём из проверенного токена, а не из параметров запроса.
        var user = await _authService.GetUserByIdAsync(User.GetUserId());
        return Ok(user);
    }

    // Регистрация
    [HttpPost("regist")]
    public async Task<IActionResult> CreateUser([FromBody] DtoCreateUser request)
    {
        // Создаём пользователя и возвращаем его данные без пароля.
        var result = await _authService.CreateUserAsync(request);
        return Ok(result);
    }

    // Вход
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] DtoLoginUser request)
    {
        // В ответ отдаём только сам токен.
        var token = await _authService.CreateTokenAsync(request.email, request.password);
        return Ok(new { token });
    }
}
