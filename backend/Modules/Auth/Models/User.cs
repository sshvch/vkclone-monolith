namespace Auth.Models;

public class User
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Email { get; set; } = string.Empty;

    // Хеш пароля, а не сам пароль.
    public string PasswordHash { get; set; } = string.Empty;

    // Время регистрации в UTC.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
