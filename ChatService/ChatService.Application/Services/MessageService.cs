using ChatService.Application.Interfaces;
using ChatService.Domain.Entities;
using Infrastructure.Models;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Shared.Models;
using Shared.Persistence;
using Shared.Services;
using Shared.Utils;

namespace ChatService.Application.Services;

public sealed class MessageService(
    IGuidManager guidManager,
    IDateTimeManager dateTimeManager,
    ICurrentUserService currentUserService,
    IReadWriteRepository<IChatEntity> repository,
    IHasCurrentUserChat hasCurrentUserChat,
    IChatFileStorage chatFileStorage)
{
    public async Task<Result<PagedListViewModel<DetailMessageItem>>> GetChatMessagesPagedAsync(Guid chatId, PageRequest pageRequest, CancellationToken cancellationToken = default)
    {
        if (!await hasCurrentUserChat.CheckAsync(chatId, cancellationToken))
        {
            return new Error("chatId", "NoAccess");
        }

        if(await repository.Get<ChatEntity>().AnyAsync(x=>x.Id==chatId && x.IsDelete == false))
        {
            return new Error("chatId", "NoAccess");
        }

        var currentUser = await currentUserService.GetCurrentUserAsync();

        var totalCount = await repository.Get<ChatMessage>()
            .Where(x => x.IsDelete == false)
            .Where(x => x.ChatId == chatId)
            .CountAsync(cancellationToken);

        //выбор сортировки порка не нужен 
        var messages = await repository.Get<ChatMessage>()
            .Include(x => x.MessageFiles.Where(x => x.IsDelete == false))
            .Include(x => x.MessageReader)
            .Where(x => x.IsDelete == false)
            .Where(x => x.ChatId == chatId)
            .OrderByDescending(x => x.CreatedAt)
            .Skip((pageRequest.Page - 1) * pageRequest.PageSize)
            .Take(pageRequest.PageSize)
            .ToListAsync(cancellationToken);

        var result = messages.Select(message =>
        {
            return new DetailMessageItem(
                Id: message.Id,
                Text: message.Text,
                CreatedAt: message.CreatedAt,
                IsViewed: message.MessageReader.Any(r => r.UserId == currentUser.UserId),
                Files: message.MessageFiles.Select(x => (BaseFileMetadataEntity)x).ToList()
                );
        });

        return result.ToPagedList(pageRequest.PageSize, totalCount);
    }

    public async Task<Result<DetailMessageItem>> CreateMessage(CreateMessageRequest createMessage, CancellationToken cancellationToken = default)
    {
        if (!await hasCurrentUserChat.CheckAsync(createMessage.ChatId, cancellationToken))
        {
            return new Error("chatId", "NoAccess");
        }

        var currentUser = await currentUserService.GetCurrentUserAsync();

        var messageId = guidManager.GetNewGuid();

        var files = new List<MessageFile>(createMessage.Files.Count);
        try
        {
            foreach (var file in createMessage.Files)
            {

                var messageFile = await chatFileStorage.PutFileAsync(createMessage.ChatId, messageId, file, cancellationToken);
                files.Add(messageFile);

            }
            var message = ChatMessage.CreateUserMessage(
                messageId,
                currentUser.UserId,
                dateTimeManager.UtcNow(),
                createMessage.ChatId,
                createMessage.Text,
                files
                );
            if (message.IsFailure)
                return Result<DetailMessageItem>.Failure(message.Errors);

            repository.Add(message.Value);

            await repository.SaveChangesAsync();
            return message.Value.ToDetailMessageItem(currentUser.UserId);

        }
        catch (Exception ex)
        {
            foreach (var item in files)
            {
                await chatFileStorage.RemoveFileAsync(createMessage.ChatId, item.ObjectName, cancellationToken);
            }
            return new Error("");
        }

    }
}

public sealed record CreateMessageRequest(Guid ChatId, string? Text, IReadOnlyList<FileMetadataModel> Files);

public sealed record DetailMessageItem(Guid Id, string? Text, DateTimeOffset CreatedAt, bool IsViewed, IEnumerable<BaseFileMetadataEntity> Files);

public static class ChatMessageMapper
{
    public static DetailMessageItem ToDetailMessageItem(
        this ChatMessage message,
        Guid currentUserId)
    {
        return new DetailMessageItem(
            Id: message.Id,
            Text: message.Text,
            CreatedAt: message.CreatedAt,
            IsViewed: message.MessageReader.Any(r => r.UserId == currentUserId),
            Files: message.MessageFiles
                .Select(x => (BaseFileMetadataEntity)x)
                .ToList()
        );
    }
}