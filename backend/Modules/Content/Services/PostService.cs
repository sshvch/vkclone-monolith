using Content.Models;
using Content.Repositories;
using Shared.Errors;

namespace Content.Services;

// Бизнес-логика постов: создание, лента, удаление и лайки.
public class PostService
{
    // Максимальная длина текста поста.
    private const int MaxTextLength = 5000;

    private readonly PostRepository _postRepository;

    // Получаем репозиторий постов через DI.
    public PostService(PostRepository postRepository)
    {
        _postRepository = postRepository;
    }

    // Создаёт пост после проверки текста.
    public async Task<Post> CreatePostAsync(string authorId, string text, string? imageUrl, Shared.Attachment? attachment = null)
    {
        if (attachment == null && string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Текст поста пустой");

        if (text.Length > MaxTextLength)
            throw new ValidationException($"Пост длиннее {MaxTextLength} символов");

        var post = new Post
        {
            AuthorId = authorId,
            Attachment = attachment,
            Text = text.Trim(),
            // Пустую ссылку на картинку сохраняем как null.
            ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim()
        };

        await _postRepository.InsertAsync(post);
        return post;
    }

    // Возвращает страницу ленты вместе с общим количеством постов.
    public async Task<(List<Post> Items, long Total)> GetFeedAsync(int page, int pageSize)
    {
        var posts = await _postRepository.GetFeedAsync(page, pageSize);
        var total = await _postRepository.CountAsync();
        return (posts, total);
    }

    // Удаляет пост, но только если его удаляет автор; комментарии чистим следом.
    public async Task DeletePostAsync(string postId, string userId)
    {
        var post = await _postRepository.FindByIdAsync(postId)
            ?? throw new NotFoundException("Пост не найден");

        // Проверка прав: чужой пост удалять нельзя.
        if (post.AuthorId != userId)
            throw new ForbiddenException("Это не ваш пост");

        await _postRepository.DeleteAsync(postId);
    }

    public async Task<Post> LikeAsync(string postId, string userId)
    {
        await _postRepository.AddLikeAsync(postId, userId);
        return await GetPostAsync(postId);
    }

    public async Task<Post> UnlikeAsync(string postId, string userId)
    {
        await _postRepository.RemoveLikeAsync(postId, userId);
        return await GetPostAsync(postId);
    }

    private async Task<Post> GetPostAsync(string postId) =>
        await _postRepository.FindByIdAsync(postId) ?? throw new NotFoundException("Пост не найден");

    public Task<Shared.Attachment?> GetImageAsync(string id) => _postRepository.GetImageAsync(id);

    public Task<IEnumerable<LikeNotification>> GetNotificationsAsync(string userId) =>
        _postRepository.GetNotificationsAsync(userId);

    public async Task MarkReadAsync(Guid id, string userId)
    {
        if (await _postRepository.MarkReadAsync(id, userId) == 0)
            throw new NotFoundException("Уведомление не найдено");
    }
}
