using Content.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;

namespace Content.Controllers;

// HTTP-контроллер для работы с комментариями к постам.
// Все методы требуют авторизации, id пользователя берётся из JWT-токена.
[ApiController]
[Authorize]
[Route("api/comments")]
public class CommentController : ControllerBase
{
    private readonly CommentService _commentService;

    // Получаем сервис комментариев через DI.
    public CommentController(CommentService commentService)
    {
        _commentService = commentService;
    }

    // Создаёт комментарий от имени текущего пользователя.
    [HttpPost]
    public async Task<IActionResult> AddComment([FromBody] AddCommentRequest request)
    {
        var comment = await _commentService.AddCommentAsync(
            request.PostId, User.GetUserId(), request.Text);
        return Ok(comment);
    }

    // Возвращает все комментарии указанного поста.
    [HttpGet("{postId}")]
    public async Task<IActionResult> GetComments(string postId)
    {
        var comments = await _commentService.GetCommentsAsync(postId);
        return Ok(comments);
    }

    // Удаляет комментарий; сервис проверяет, что это автор комментария.
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteComment(string id)
    {
        await _commentService.DeleteCommentAsync(id, User.GetUserId());
        return NoContent();
    }
}

// Тело запроса на добавление комментария: к какому посту и какой текст.
public class AddCommentRequest
{
    public string PostId { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
