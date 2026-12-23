using Content.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;

namespace Content.Controllers;

// HTTP-контроллер для постов: создание, лента, удаление и лайки.
// Все методы требуют авторизации, автор определяется по JWT-токену.
[ApiController]
[Authorize]
[Route("api/posts")]
public class PostController : ControllerBase
{
    private readonly PostService _postService;

    // Получаем сервис постов через DI.
    public PostController(PostService postService)
    {
        _postService = postService;
    }

    // Создаёт пост от имени текущего пользователя.
    [HttpPost]
    public async Task<IActionResult> CreatePost([FromBody] CreatePostRequest request)
    {
        var post = await _postService.CreatePostAsync(
            User.GetUserId(), request.Text, request.ImageUrl);
        return Ok(post);
    }

    [HttpPost("image")]
    [RequestSizeLimit(Shared.Attachment.PhotoLimit + Shared.Attachment.MiB)]
    public async Task<IActionResult> PublishImage(IFormFile file, [FromForm] string? text, CancellationToken token)
    {
        var image = await Shared.Attachment.ReadAsync(file, token, Shared.Attachment.PhotoLimit);
        if (image.ImageType == null)
            throw new Shared.Errors.ValidationException("Поддерживаются JPEG, PNG, GIF и WebP");
        return Ok(await _postService.CreatePostAsync(User.GetUserId(), text ?? "", null, image));
    }

    [HttpGet("{id}/image")]
    public async Task<IActionResult> Image(string id)
    {
        var image = await _postService.GetImageAsync(id);
        if (image?.ImageType == null) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(image.Data, image.ImageType);
    }

    // Отдаёт страницу постов с общим количеством для пагинации.
    [HttpGet("feed")]
    public async Task<IActionResult> GetFeed(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        // Защищаемся от нулевой/отрицательной страницы и слишком большого размера.
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var (items, total) = await _postService.GetFeedAsync(page, pageSize);
        return Ok(new { items, total, page, pageSize });
    }

    // Удаляет пост; сервис проверяет, что это автор поста.
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeletePost(string id)
    {
        await _postService.DeletePostAsync(id, User.GetUserId());
        return NoContent();
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> Notifications()
        => Ok(await _postService.GetNotificationsAsync(User.GetUserId()));

    [HttpPost("notifications/{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        await _postService.MarkReadAsync(id, User.GetUserId());
        return NoContent();
    }

    // Добавляет лайк текущего пользователя к посту.
    [HttpPost("{id}/like")]
    public async Task<IActionResult> Like(string id)
    {
        var post = await _postService.LikeAsync(id, User.GetUserId());
        return Ok(post);
    }

    // Снимает лайк текущего пользователя с поста.
    [HttpDelete("{id}/like")]
    public async Task<IActionResult> Unlike(string id)
    {
        var post = await _postService.UnlikeAsync(id, User.GetUserId());
        return Ok(post);
    }
}

// Тело запроса на создание поста: текст и необязательная ссылка на картинку.
public class CreatePostRequest
{
    public string Text { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}
