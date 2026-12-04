using Authentication.Contract.Constants;
using ChatService.Application.Services;
using Infrastructure.Middleware;
using Infrastructure.Models;
using Microsoft.AspNetCore.Mvc;
using Shared.Models;

namespace ChatService.API.Controllers;

[AuthFilter(Roles.User)]
public class ChatController(
    ILogger<BaseApiController> logger,
    ChatService.Application.Services.ChatService chatService
    ) : BaseApiController(logger)
{

    [HttpGet("list")]
    public async Task<IActionResult> GetUserChatList([FromQuery] PageRequest pageRequest, CancellationToken cancellationToken)
    {
        var result = await chatService.GetUserChatListPaged(pageRequest, cancellationToken);
        return Ok(result);
    }

    [HttpGet("item/{id:guid}")]
    public async Task<IActionResult> GetChatDetail(Guid id, CancellationToken cancellationToken)
    {

        return Ok(await chatService.GetChatItem(id, cancellationToken));
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateChat([FromBody] CreateUserChatRequest chatRequest, CancellationToken cancellationToken)
    {
        var result = chatService.CreateChat(chatRequest, cancellationToken);
        return Ok(await result);
    }
}
