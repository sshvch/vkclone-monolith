using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Security;
using Users.Services;

namespace Users.Controllers;

[ApiController]
[Authorize]
[Route("api/notifications")]
public class NotificationsController(UserService users) : ControllerBase
{
    [HttpGet("count")]
    public async Task<IActionResult> Count() =>
        Ok(new { unreadCount = await users.CountUnreadAsync(User.GetUserId()) });
}
