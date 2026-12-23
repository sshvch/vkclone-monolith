namespace Content.Models;

public class Post
{
    public Shared.Attachment? Attachment { get; set; }

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    // id пользователя-автора поста.
    public Author? Author { get; set; }
    public string AuthorId { get; set; } = string.Empty;

    // Текст поста.
    public string Text { get; set; } = string.Empty;

    // Необязательная ссылка на картинку.
    public string? ImageUrl { get; set; }

    // Список id пользователей, поставивших лайк (заодно защищает от повторов).
    public string[] Likes { get; set; } = [];

    // Время создания в UTC.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
