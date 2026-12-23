using System.ComponentModel.DataAnnotations;

namespace Auth.DTOs.Auth;

// Данные для регистрации нового пользователя.
public class DtoCreateUser
{
    // Имя пользователя, обязательно и не длиннее 50 символов.
    [Required(ErrorMessage = "Имя обязательно")]
    [StringLength(50, ErrorMessage = "Имя не длиннее 50 символов")]
    public string firstName { get; set; } = string.Empty;

    // Фамилия пользователя.
    [Required(ErrorMessage = "Фамилия обязательна")]
    [StringLength(50, ErrorMessage = "Фамилия не длиннее 50 символов")]
    public string lastName { get; set; } = string.Empty;

    // Пароль в открытом виде; хранится только его хеш.
    [Required(ErrorMessage = "Пароль обязателен")]
    [MinLength(6, ErrorMessage = "Пароль не короче 6 символов")]
    [MaxLength(100, ErrorMessage = "Пароль не длиннее 100 символов")]
    public string password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email обязателен")]
    [EmailAddress(ErrorMessage = "Некорректный email")]
    [MaxLength(200, ErrorMessage = "Email не длиннее 200 символов")]
    public string email { get; set; } = string.Empty;
}
