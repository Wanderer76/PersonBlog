using Shared;
using Shared.Services;

namespace ChatService.Domain.Entities;

public sealed class ChatEntity : IChatEntity, ISoftDelete
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public bool IsDelete { get; private set; }
    public DateTimeOffset? DeleteDateTime { get; private set; }
    public List<ChatMemberLink> ChatMembers { get; private set; } = [];
    public List<ChatMessage> Messages { get; private set; } = [];

    private ChatEntity()
    {

    }

    private ChatEntity(Guid id, string title, DateTimeOffset createdAt, bool isDelete, DateTimeOffset? deleteDateTime, List<ChatMemberLink> chatMembers, List<ChatMessage> messages)
    {
        Id = id;
        Title = title;
        CreatedAt = createdAt;
        IsDelete = isDelete;
        DeleteDateTime = deleteDateTime;
        ChatMembers = chatMembers;
        Messages = messages ?? [];
    }

    public static Result<ChatEntity> Create(IGuidManager guidManager, string title, DateTimeOffset createdAt, IEnumerable<ChatParticipant> chatMembers)
    {
        if (chatMembers == null || chatMembers?.Any() == false)
        {
            return Result<ChatEntity>.Failure(new Shared.Utils.Error("chatMembers", "Невозможно создать чат без участников"));
        }
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result<ChatEntity>.Failure(new Shared.Utils.Error("title", "Название не может быть пустым"));

        }
        var chatId = guidManager.GetNewGuid();
        return new ChatEntity(chatId, title, createdAt, false, null, [.. chatMembers.Select(x => new ChatMemberLink(chatId, x.UserId, x.IsCreator, x.Name))], [ChatMessage.GetNewChatTechMessage(guidManager, createdAt, chatId)]);
    }
}

public sealed record ChatParticipant(Guid UserId, bool IsCreator, string Name);