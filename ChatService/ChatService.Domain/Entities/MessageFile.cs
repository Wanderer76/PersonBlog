using Shared;
using Shared.Models;
using System.ComponentModel.DataAnnotations.Schema;

namespace ChatService.Domain.Entities;

public class MessageFile : BaseFileMetadataEntity, IChatEntity, ISoftDelete
{
    public Guid MessageId { get; set; }
    public bool IsDelete { get; private set; }
    public DateTimeOffset? DeleteDateTime { get; private set; }

    [ForeignKey(nameof(MessageId))]
    public ChatMessage Message { get; private set; } = null!;
}
