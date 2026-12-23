using Shared.Errors;
using Users.DTOs;
using Users.Models;
using Users.Repositories;

namespace Users.Services;

// Профили пользователей и всё, что с ними связано:
// друзья, заявки, аватарки.
public class UserService
{
    // Ограничения на длину полей и размер аватарки.
    private const int MaxNameLength = 50;
    private const int MaxStatusLength = 200;

    private readonly UserRepository _userRepository;
    private readonly FriendshipRepository _friendshipRepository;

    private readonly NotificationRepository _notifications;

    public Task<long> CountUnreadAsync(string userId) => _notifications.CountUnreadAsync(userId);

    public UserService(
        NotificationRepository notifications,
        UserRepository userRepository,
        FriendshipRepository friendshipRepository)
    {
        _notifications = notifications;
        _userRepository = userRepository;
        _friendshipRepository = friendshipRepository;
    }

    // Возвращает профиль пользователя вместе с количеством друзей.
    public async Task<DtoUser> GetProfileAsync(string userId)
    {
        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        return await ToDtoUserAsync(user);
    }

    // Страница пользователей для вкладки «Все пользователи»:
    // поиск, пагинация и признаки дружбы для кнопок на карточках.
    public async Task<(List<DtoUserListItem> Items, long Total)> GetUsersAsync(
        string currentUserId,
        int page,
        int pageSize,
        string? search)
    {
        // Одна страница пользователей.
        var users = await _userRepository.GetUsersAsync(currentUserId, page, pageSize, search);

        // Общее количество нужно фронту для «Страница X из Y».
        var total = await _userRepository.CountUsersAsync(currentUserId, search);

        var items = await BuildUserListItemsAsync(currentUserId, users);
        return (items, total);
    }

    public Task<Shared.Attachment?> GetAvatarAsync(string version) =>
        _userRepository.GetAvatarAsync(version);

    // Список друзей пользователя, отсортированный по имени.
    public async Task<List<DtoUserListItem>> GetFriendsAsync(string userId)
    {
        // Сначала берём id всех друзей.
        var friendIds = await _friendshipRepository.GetFriendIdsAsync(userId);
        if (friendIds.Count == 0) return new List<DtoUserListItem>();

        // Потом одним запросом достаём самих пользователей.
        var friends = await _userRepository.FindByIdsAsync(friendIds);
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(friends.Select(f => f.Id));

        return friends
            .OrderBy(f => f.FirstName)
            .ThenBy(f => f.LastName)
            .Select(f => new DtoUserListItem(
                f,
                counts.GetValueOrDefault(f.Id),
                isFriend: true,          // это и есть список друзей
                hasOutgoingRequest: false))
            .ToList();
    }

    // Публичный профиль другого пользователя: без email и телефона.
    public async Task<DtoPublicUser> GetPublicUserAsync(string currentUserId, string targetUserId)
    {
        var target = await _userRepository.FindUserById(targetUserId)
            ?? throw new NotFoundException("Пользователь не найден");

        // Проверяем, друзья ли мы с этим человеком.
        var friendship = await _friendshipRepository.FindBetweenAsync(currentUserId, targetUserId);
        var isFriend = friendship?.Status == FriendshipStatus.Accepted;
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(targetUserId);

        return new DtoPublicUser(target, friendsCount, isFriend);
    }

    // Удаляет дружбу между текущим пользователем и указанным.
    public Task RemoveFriendAsync(string userId, string friendId)
        => _friendshipRepository.DeleteBetweenAsync(userId, friendId);

    // Обновляет редактируемые поля профиля после проверок.
    public async Task<DtoUser> UpdateProfileAsync(string userId, DtoUpdateProfile request)
    {
        var firstName = request.FirstName.Trim();
        var lastName = request.LastName.Trim();

        // Имя и фамилия обязательны.
        if (string.IsNullOrEmpty(firstName) || string.IsNullOrEmpty(lastName))
            throw new ValidationException("Имя и фамилия обязательны");

        // Имя и фамилия не длиннее 50 символов.
        if (firstName.Length > MaxNameLength || lastName.Length > MaxNameLength)
            throw new ValidationException($"Имя и фамилия не длиннее {MaxNameLength} символов");

        // Статус не длиннее 200 символов.
        if (request.Status?.Trim().Length > MaxStatusLength)
            throw new ValidationException($"Статус не длиннее {MaxStatusLength} символов");

        var user = await _userRepository.FindUserById(userId)
            ?? throw new NotFoundException("Пользователь не найден");

        user.FirstName = firstName;
        user.LastName = lastName;
        user.City = Clean(request.City);
        user.Phone = Clean(request.Phone);
        user.Status = Clean(request.Status);

        await _userRepository.UpdateAsync(user);
        return await ToDtoUserAsync(user);
    }

    public async Task<DtoUser> UpdateAvatarAsync(string userId, IFormFile file)
    {
        var image = await Shared.Attachment.ReadAsync(file, CancellationToken.None, Shared.Attachment.AvatarLimit);
        if (image.ImageType == null) throw new ValidationException("Выберите JPEG, PNG, GIF или WebP");
        await _userRepository.SaveAvatarAsync(userId, image);
        return await GetProfileAsync(userId);
    }

    public async Task<DtoUser> DeleteAvatarAsync(string userId)
    {
        await _userRepository.DeleteAvatarAsync(userId);
        return await GetProfileAsync(userId);
    }

    // Собирает DTO для списка пользователей: количество друзей
    // и признаки «друг» / «заявка отправлена».
    private async Task<List<DtoUserListItem>> BuildUserListItemsAsync(
        string currentUserId,
        IEnumerable<User> users)
    {
        var userList = users.ToList();
        if (userList.Count == 0) return new List<DtoUserListItem>();

        // id друзей и тех, кому отправлена заявка, — для кнопок на карточке.
        var friendIds = (await _friendshipRepository.GetFriendIdsAsync(currentUserId)).ToHashSet();
        var outgoingIds = (await _friendshipRepository.GetOutgoingPendingIdsAsync(currentUserId))
            .ToHashSet();

        // Считаем друзей только для пользователей текущей страницы.
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(
            userList.Select(u => u.Id));

        return userList
            .Select(u => new DtoUserListItem(
                u,
                counts.GetValueOrDefault(u.Id),
                friendIds.Contains(u.Id),
                outgoingIds.Contains(u.Id)))
            .ToList();
    }

    // Добавляет к профилю количество друзей.
    private async Task<DtoUser> ToDtoUserAsync(User user)
    {
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(user.Id);
        return new DtoUser(user, friendsCount);
    }

    // Обрезает пробелы по краям; пустую строку превращает в null.
    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
