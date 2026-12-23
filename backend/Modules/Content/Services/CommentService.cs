using Content.Models;
using Content.Repositories;
using Shared.Errors;

namespace Content.Services;

// Бизнес-логика комментариев: проверка текста и прав на удаление.
public class CommentService
{
    // Максимальная длина текста комментария.
    private const int MaxTextLength = 2000;

    private readonly CommentRepository _commentRepository;

    // Получаем репозиторий комментариев через DI.
    public CommentService(CommentRepository commentRepository)
    {
        _commentRepository = commentRepository;
    }

    // Добавляет комментарий после проверки поста и текста.
    public async Task<Comment> AddCommentAsync(string postId, string authorId, string text)
    {

        if (string.IsNullOrWhiteSpace(postId))
            throw new ValidationException("Не указан пост");

        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Текст комментария пустой");

        if (text.Length > MaxTextLength)
            throw new ValidationException($"Комментарий длиннее {MaxTextLength} символов");

        var comment = new Comment
        {
            PostId = postId,
            AuthorId = authorId,
            Text = text.Trim()
        };

        await _commentRepository.InsertAsync(comment);
        return comment;
    }

    // Возвращает комментарии указанного поста.
    public async Task<List<Comment>> GetCommentsAsync(string postId)
    {
        return await _commentRepository.GetByPostIdAsync(postId);
    }

    // Удаляет комментарий, но только если его удаляет автор.
    public async Task DeleteCommentAsync(string commentId, string userId)
    {
        var comment = await _commentRepository.FindByIdAsync(commentId)
            ?? throw new NotFoundException("Комментарий не найден");

        // Проверка прав: чужой комментарий удалять нельзя.
        if (comment.AuthorId != userId)
            throw new ForbiddenException("Это не ваш комментарий");

        await _commentRepository.DeleteAsync(commentId);
    }
}
