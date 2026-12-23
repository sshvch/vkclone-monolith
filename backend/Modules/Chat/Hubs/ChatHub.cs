using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Chat.Services;
using Shared.Errors;

namespace Chat.Hubs;

// SignalR-хаб для чата в реальном времени.
// Клиент вызывает SendMessage, а сервер шлёт ReceiveMessage получателю и отправителю.
[Authorize]
public class ChatHub : Hub
{
    private readonly ChatService _chatService;

    // Получаем сервис чата через DI.
    public ChatHub(ChatService chat)
    {
        _chatService = chat;
    }

    // Сохраняет сообщение и рассылает его обоим участникам.
    public async Task SendMessage(string toUserId, string text)
    {
        // UserIdentifier берётся из JWT, поэтому подделать отправителя нельзя.
        var fromUserId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(fromUserId))
            throw new HubException("Не авторизован");

        try
        {
            var message = await _chatService.SendAsync(fromUserId, toUserId, text);

            // Отправляем получателю и дублируем отправителю, чтобы у него сразу появилось сообщение.
            await Clients.User(toUserId).SendAsync("ReceiveMessage", message);
            await Clients.Caller.SendAsync("ReceiveMessage", message);
        }
        catch (AppException ex)
        {
            // Ошибки бизнес-логики отдаём клиенту как HubException.
            throw new HubException(ex.Message);
        }
    }
}
