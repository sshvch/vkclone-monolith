using System.ComponentModel.DataAnnotations;

namespace Auth.DTOs.Auth;

// Данные для входа в систему.
public class DtoLoginUser
{
    // Email пользователя.
    [Required(ErrorMessage = "Email обязателен")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    public string email { get; set; } = string.Empty;

    // Пароль, который будет сверен с хешем.
    [Required(ErrorMessage = "Пароль обязателен")]
    public string password { get; set; } = string.Empty;
}
