namespace Content.Models;

public class Comment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

 
    // id поста, к которому относится комментарий.
    public string PostId { get; set; } = string.Empty;

    // id пользователя, написавшего комментарий.
    public Author? Author { get; set; }
    public string AuthorId { get; set; } = string.Empty;

    // Текст комментария.
    public string Text { get; set; } = string.Empty;

    // Время создания в UTC.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
