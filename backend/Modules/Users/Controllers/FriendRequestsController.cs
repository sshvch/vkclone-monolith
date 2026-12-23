using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;
using Users.Services;

namespace Users.Controllers;

// HTTP-точка входа для работы с заявками в друзья:
// отправка, список входящих, принятие, отклонение и отметка прочитанной.
[ApiController]
[Authorize]
[Route("api/users/me/friend-requests")]
public class FriendRequestsController : ControllerBase
{
    private readonly FriendRequestService _friendRequestService;

    // Получаем сервис заявок через DI.
    public FriendRequestsController(FriendRequestService friendRequests)
    {
        _friendRequestService = friendRequests;
    }

    // Отправить заявку
    [HttpPost("{userId}")]
    public async Task<IActionResult> Send(string userId)
    {
        // Текущего пользователя берём из токена, а не из тела запроса.
        var request = await _friendRequestService.SendAsync(User.GetUserId(), userId);
        return Ok(request);
    }

    // Входящие заявки
    [HttpGet]
    public async Task<IActionResult> GetIncoming()
    {
        var requests = await _friendRequestService.GetIncomingAsync(User.GetUserId());
        return Ok(requests);
    }

    // Принять заявку
    [HttpPost("{id}/accept")]
    public async Task<IActionResult> Accept(string id)
    {
        await _friendRequestService.AcceptAsync(User.GetUserId(), id);
        return NoContent();
    }

    // Отклонить заявку
    [HttpPost("{id}/decline")]
    public async Task<IActionResult> Decline(string id)
    {
        await _friendRequestService.DeclineAsync(User.GetUserId(), id);
        return NoContent();
    }

    // Отметить заявку прочитанной
    [HttpPost("{id}/read")]
    public async Task<IActionResult> MarkRead(string id)
    {
        await _friendRequestService.MarkReadAsync(User.GetUserId(), id);
        return NoContent();
    }
}
