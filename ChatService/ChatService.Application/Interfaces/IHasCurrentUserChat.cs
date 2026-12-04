using ChatService.Domain.Entities;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Shared.Persistence;

namespace ChatService.Application.Interfaces;

public interface IHasCurrentUserChat
{
    ValueTask<bool> CheckAsync(Guid chatId, CancellationToken cancellationToken = default);
}

public class HasCurrentUserChat(ICurrentUserService currentUserService, IReadRepository<IChatEntity> repository) : IHasCurrentUserChat
{
    public async ValueTask<bool> CheckAsync(Guid chatId, CancellationToken cancellationToken = default)
    {
        var currentUser = await currentUserService.GetCurrentUserAsync();

        return await repository.Get<ChatMemberLink>()
             .Where(x => x.ChatMemberId == currentUser.UserId && x.ChatId == chatId && x.ChatEntity.IsDelete == false)
             .AnyAsync(cancellationToken);
    }
}