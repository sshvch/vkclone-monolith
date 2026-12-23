using Chat.DTOs;
using Chat.Models;
using Chat.Repositories;
using Shared.Errors;

namespace Chat.Services;

// Бизнес-логика чата: проверка сообщения и работа с историей переписки.
public class ChatService
{
    // Максимальная длина сообщения.
    private const int MaxMessageLength = 2000;

    private readonly MessageRepository _messageRepository;

    // Получаем репозиторий сообщений через DI.
    public ChatService(MessageRepository messages)
    {
        _messageRepository = messages;
    }

    // Отправляет сообщение после проверки текста и получателя.
    public async Task<DtoMessage> SendAsync(string fromUserId, string toUserId, string text, Shared.Attachment? attachment = null)
    {
        if (attachment == null && string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Сообщение пустое");

        if (text.Length > MaxMessageLength)
            throw new ValidationException($"Сообщение длиннее {MaxMessageLength} символов");

        // Не даём писать самому себе.
        if (fromUserId == toUserId)
            throw new ValidationException("Нельзя писать самому себе");

        var message = new ChatMessage
        {
            FromUserId = fromUserId,
            ToUserId = toUserId,
            ConversationId = ChatMessage.BuildConversationId(fromUserId, toUserId),
            Attachment = attachment,
            Text = text.Trim()
        };

        await _messageRepository.AddAsync(message);

        return new DtoMessage(message);
    }

    public Task<Shared.Attachment?> GetFileAsync(string id, string userId) =>
        _messageRepository.GetFileAsync(id, userId);

    // Возвращает историю переписки с собеседником в виде DTO.
    public async Task<List<DtoMessage>> GetHistoryAsync(string userId, string peerId, int limit = 100)
    {
        var conversationId = ChatMessage.BuildConversationId(userId, peerId);
        var messages = await _messageRepository.GetConversationAsync(conversationId, limit);
        return messages.Select(m => new DtoMessage(m)).ToList();
    }
}
