using Shared.Errors;
using Users.DTOs;
using Users.Models;
using Users.Repositories;

namespace Users.Services;

// Логика заявок в друзья: отправка, получение входящих,
// принятие, отклонение и отметка прочитанной.
public class FriendRequestService
{
    private readonly FriendshipRepository _friendshipRepository;
    private readonly UserRepository _userRepository;

    // Получаем репозитории связей и пользователей через DI.
    public FriendRequestService(
        FriendshipRepository friendships,
        UserRepository users)
    {
        _friendshipRepository = friendships;
        _userRepository = users;
    }

    // Отправляет заявку от текущего пользователя другому.
    public async Task<DtoFriendRequest> SendAsync(string fromUserId, string toUserId)
    {
        // Заявку самому себе отправлять нельзя.
        if (fromUserId == toUserId)
            throw new ValidationException("Нельзя отправить заявку самому себе");

        var me = await _userRepository.FindUserById(fromUserId)
            ?? throw new NotFoundException("Ваш профиль не найден");

        if (await _userRepository.FindUserById(toUserId) is null)
            throw new NotFoundException("Пользователь не найден");

        var existing = await _friendshipRepository.FindBetweenAsync(fromUserId, toUserId);

        if (existing?.Status == FriendshipStatus.Accepted)
            throw new ConflictException("Пользователь уже у вас в друзьях");

        if (existing?.Status == FriendshipStatus.Pending)
            throw new ConflictException("Заявка уже отправлена или ожидает ответа");

        var (a, b) = Friendship.OrderPair(fromUserId, toUserId);
        var request = new Friendship { UserA = a, UserB = b, RequestedBy = fromUserId };
        if (!await _friendshipRepository.TrySendAsync(request))
            throw new ConflictException("Заявка уже существует");

        // В карточке отправителя показываем актуальное число его друзей.
        var friendsCount = (int)await _friendshipRepository.CountAcceptedAsync(fromUserId);
        return new DtoFriendRequest(request, me, friendsCount);
    }

    // Возвращает входящие заявки вместе с данными отправителей.
    public async Task<List<DtoFriendRequest>> GetIncomingAsync(string userId)
    {
        var incoming = await _friendshipRepository.GetIncomingPendingAsync(userId);

        if (incoming.Count == 0) return [];

        // Пакетно загружаем отправителей и количество друзей,
        // чтобы не делать запрос на каждую заявку.
        var senders = await _userRepository.FindByIdsAsync(incoming.Select(f => f.RequestedBy));
        var byId = senders.ToDictionary(u => u.Id);
        var counts = await _friendshipRepository.CountAcceptedForUsersAsync(senders.Select(u => u.Id));

        return incoming
            .Select(f => new DtoFriendRequest(
                f,
                byId.GetValueOrDefault(f.RequestedBy),
                counts.GetValueOrDefault(f.RequestedBy)))
            .ToList();
    }

    public Task AcceptAsync(string userId, string requestId) =>
        ProcessAsync(userId, requestId, FriendshipStatus.Accepted);

    public Task DeclineAsync(string userId, string requestId) =>
        ProcessAsync(userId, requestId, FriendshipStatus.Declined);

    public Task MarkReadAsync(string userId, string requestId) =>
        ProcessAsync(userId, requestId, FriendshipStatus.Pending);

    private async Task ProcessAsync(string userId, string requestId, string status)
    {
        if (await _friendshipRepository.TryProcessAsync(requestId, userId, status)) return;

        // Дополнительный запрос нужен лишь для пояснения причины отказа.
        var request = await _friendshipRepository.FindByIdAsync(requestId)
            ?? throw new NotFoundException("Заявка не найдена");
        if (request.UserA != userId && request.UserB != userId)
            throw new ForbiddenException("Это не ваша заявка");
        if (request.RequestedBy == userId)
            throw new ValidationException("Нельзя обработать свою заявку");
        throw new ConflictException("Заявка уже обработана");
    }
}
