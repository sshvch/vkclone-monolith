namespace Users.Models;

// Запись о связи двух пользователей: заявка, дружба или отказ.
public class Friendship
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    // Пара участников хранится в отсортированном порядке (см. OrderPair),
    // чтобы одна и та же связь не дублировалась.
    public string UserA { get; set; } = string.Empty;

    public string UserB { get; set; } = string.Empty;

    // Текущее состояние связи: pending / accepted / declined.
    public string Status { get; set; } = FriendshipStatus.Pending;

    // Кто именно отправил заявку — нужен, чтобы отличить входящую от исходящей.
    public string RequestedBy { get; set; } = string.Empty;

    public bool IsRead { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;


    /// Пара друзей хранится в одном порядке, чтобы (A, B) и (B, A) были одной записью.
    public static (string UserA, string UserB) OrderPair(string firstUserId, string secondUserId)
        => string.CompareOrdinal(firstUserId, secondUserId) <= 0
            ? (firstUserId, secondUserId)
            : (secondUserId, firstUserId);
}

// Допустимые состояния связи в друзьях.
public static class FriendshipStatus
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";
    public const string Declined = "declined";
}
