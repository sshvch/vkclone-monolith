using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Chat.Services;
using Chat.Hubs;
using Microsoft.AspNetCore.SignalR;
using Shared.Security;

namespace Chat.Controllers;

// HTTP-контроллер истории сообщений; доступен только авторизованным.
[ApiController]
[Authorize]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly ChatService _chatService;

    // Получаем сервис чата через DI.
    public MessagesController(ChatService chat)
    {
        _chatService = chat;
    }

    [HttpPost("{peerId}/file")]
    [RequestSizeLimit(Shared.Attachment.FileLimit + Shared.Attachment.MiB)]
    public async Task<IActionResult> Upload(string peerId, IFormFile file, [FromForm] string? text,
        [FromServices] IHubContext<ChatHub> hub, CancellationToken token)
    {
        var sender = User.GetUserId();
        var attachment = await Shared.Attachment.ReadAsync(file, token);
        var message = await _chatService.SendAsync(sender, peerId, text ?? "", attachment);
        await hub.Clients.Users(sender, peerId).SendAsync("ReceiveMessage", message);
        return Ok(message);
    }

    [HttpGet("{id}/file")]
    public async Task<IActionResult> Download(string id)
    {
        var file = await _chatService.GetFileAsync(id, User.GetUserId());
        if (file == null) return NotFound();
        Response.Headers.CacheControl = "private, no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(file.Data, file.ImageType ?? "application/octet-stream", file.Name);
    }

    // Возвращает последние сообщения между текущим пользователем и собеседником.
    [HttpGet("{peerId}")]
    public async Task<IActionResult> GetHistory(string peerId, [FromQuery] int limit = 100)
    {
        // Ограничиваем размер выборки, чтобы не отдавать слишком много за раз.
        limit = Math.Clamp(limit, 1, 200);

        var messages = await _chatService.GetHistoryAsync(User.GetUserId(), peerId, limit);
        return Ok(messages);
    }
}
