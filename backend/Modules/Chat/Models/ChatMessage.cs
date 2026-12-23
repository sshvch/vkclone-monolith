namespace Chat.Models;

public class ChatMessage
{
    public Shared.Attachment? Attachment { get; set; }

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    // id отправителя.
    public string FromUserId { get; set; } = string.Empty;

    // id получателя.
    public string ToUserId { get; set; } = string.Empty;

    // Ключ диалога: id двух участников в отсортированном порядке.
    // Благодаря ему (A, B) и (B, A) дают одно и то же значение.
    public string ConversationId { get; set; } = string.Empty;

    // Собирает ключ диалога так, чтобы порядок участников не имел значения.
    public static string BuildConversationId(string firstUserId, string secondUserId) =>
        string.CompareOrdinal(firstUserId, secondUserId) < 0
            ? $"{firstUserId}:{secondUserId}"
            : $"{secondUserId}:{firstUserId}";

    // Текст сообщения.
    public string Text { get; set; } = string.Empty;

    // Время отправки в UTC.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
