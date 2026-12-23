using Users.Models;

namespace Users.DTOs;

// DTO одной заявки в друзья: кто отправил, кому и в каком она состоянии.
public class DtoFriendRequest
{
    // Пустой конструктор нужен для десериализации.
    public DtoFriendRequest() { }

    // Собирает DTO из записи дружбы и данных отправителя.
    public DtoFriendRequest(Friendship friendship, User? fromUser, int fromUserFriendsCount)
    {
        Id = friendship.Id;
        FromUserId = friendship.RequestedBy;

        // В Friendship пара id хранится в произвольном порядке,
        // поэтому второго участника вычисляем как «не отправитель».
        ToUserId = friendship.UserA == friendship.RequestedBy
            ? friendship.UserB
            : friendship.UserA;

        Status = friendship.Status;
        IsRead = friendship.IsRead;
        CreatedAt = friendship.CreatedAt;

        // Отправитель может быть уже удалён — тогда поле остаётся пустым.
        FromUser = fromUser is null
            ? null
            : new DtoUserListItem(fromUser, fromUserFriendsCount, false, false);
    }

    public string Id { get; set; } = string.Empty;
    public string FromUserId { get; set; } = string.Empty;
    public string ToUserId { get; set; } = string.Empty;
    public DtoUserListItem? FromUser { get; set; }
    public string Status { get; set; } = FriendshipStatus.Pending;
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}
