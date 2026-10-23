using System.ComponentModel.DataAnnotations.Schema;

namespace ChatService.Domain.Entities;

public class MessageReader : IChatEntity
{
    public Guid MessageId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    [ForeignKey(nameof(MessageId))]
    public ChatMessage Message { get; private set; }

    public MessageReader(Guid messageId, Guid userId, DateTimeOffset createdAt)
    {
        MessageId = messageId;
        UserId = userId;
        CreatedAt = createdAt;
    }
}
