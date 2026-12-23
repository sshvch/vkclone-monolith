using Users.Models;

namespace Auth.DTOs.Auth;

// Ответ с публичными данными пользователя (без пароля).
public class DtoUserResponse
{
    // Пустой конструктор нужен для десериализации.
    public DtoUserResponse() { }

    // Заполняет DTO из сущности User.
    public DtoUserResponse(User user)
    {
        Id = user.Id;
        firstName = user.FirstName;
        lastName = user.LastName;
        email = user.Email;
        createdAt = user.CreatedAt;
    }

    // Идентификатор пользователя.
    public string Id { get; set; } = string.Empty;
    public string firstName { get; set; } = string.Empty;
    public string lastName { get; set; } = string.Empty;
    public string email { get; set; } = string.Empty;
    // Дата регистрации.
    public DateTime createdAt { get; set; }
}
