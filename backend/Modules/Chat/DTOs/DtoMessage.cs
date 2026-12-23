using Chat.Models;

namespace Chat.DTOs;

// DTO сообщения для отдачи наружу, чтобы не светить лишние поля модели.
public class DtoMessage
{
    public Shared.Attachment? Attachment { get; set; }

    // Пустой конструктор нужен для десериализации.
    public DtoMessage() { }

    // Собирает DTO из доменной модели сообщения.
    public DtoMessage(ChatMessage message)
    {
        Id = message.Id;
        Attachment = message.Attachment;
        FromUserId = message.FromUserId;
        ToUserId = message.ToUserId;
        Text = message.Text;
        CreatedAt = message.CreatedAt;
    }

    public string Id { get; set; } = string.Empty;
    public string FromUserId { get; set; } = string.Empty;
    public string ToUserId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
