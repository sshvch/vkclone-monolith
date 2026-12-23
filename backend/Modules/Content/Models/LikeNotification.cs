namespace Content.Models;

public class LikeNotification
{
    public Guid Id { get; set; }
    public string PostId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? AvatarUrl { get; set; }
    public string Preview { get; set; } = "";
}
