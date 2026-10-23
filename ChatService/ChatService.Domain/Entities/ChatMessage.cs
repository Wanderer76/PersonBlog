using Shared;
using Shared.Services;

namespace ChatService.Domain.Entities;

public class ChatMessage : IChatEntity, ISoftDelete
{
    public Guid Id { get; private set; }
    public Guid ChatId { get; private set; }
    public Guid CreatorUserId { get; private set; }
    public string? Text { get; private set; }
    public MessageType MessageType { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ChangedAt { get; private set; }
    public bool IsDelete { get; private set; }
    public DateTimeOffset? DeleteDateTime { get; private set; }
    public List<MessageFile> MessageFiles { get; private set; } = [];
    public List<MessageReader> MessageReader { get; private set; } = [];
    public ChatEntity ChatEntity { get; private set; } = null!;

    public static Result<ChatMessage> CreateUserMessage(Guid id, Guid creatorUserId, DateTimeOffset createdAt, Guid chatId, string? text, IEnumerable<MessageFile> files)
    {
        var messageFiles = files?.ToList() ?? [];
        if (text.IsNullOrWhiteSpace() && messageFiles.Count == 0)
        {
            return Result<ChatMessage>.Failure(new Shared.Utils.Error("text", "Сообщение должно содержать текст или вложение"));
        }

        return new ChatMessage
        {
            Id = id,
            CreatorUserId = creatorUserId,
            CreatedAt = createdAt,
            ChatId = chatId,
            Text = text,
            MessageFiles = messageFiles,
            MessageReader = [new MessageReader(id,creatorUserId,createdAt)]
        };
    }

    public static ChatMessage GetNewChatTechMessage(IGuidManager guidManager, DateTimeOffset createdAt, Guid chatId)
    {
        return new ChatMessage
        {
            Id = guidManager.GetNewGuid(),
            ChatId = chatId,
            CreatedAt = createdAt,
            Text = "ЧатСоздан",
            MessageType = MessageType.TechMessage
        };
    }

}

public enum MessageType
{
    UserTextMessage,
    UserFileMessage,
    TechMessage,
}