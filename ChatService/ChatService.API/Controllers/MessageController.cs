using Authentication.Contract.Constants;
using ChatService.Application.Services;
using Infrastructure.Middleware;
using Infrastructure.Models;
using Microsoft.AspNetCore.Mvc;
using Shared.Models;

namespace ChatService.API.Controllers;

[AuthFilter(Roles.User)]
public class MessageController(
    MessageService messageService,
    ILogger<BaseApiController> logger
    )
    : BaseApiController(logger)
{

    [HttpPost("create")]
    public async Task<IActionResult> CrateMessage(CreateMessageRequest request, CancellationToken cancellationToken = default)
    {
        var result = await messageService.CreateMessage(request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("list/{chatId:guid}")]
    public async Task<IActionResult> GetMessagesPaged(Guid chatId, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        var result = await messageService.GetChatMessagesPagedAsync(chatId, pageRequest, cancellationToken);
        return Ok(result);
    }
}
