using System.ComponentModel.DataAnnotations.Schema;

namespace ChatService.Domain.Entities;

public class ChatMemberLink : IChatEntity
{
    public Guid ChatId { get; private set; }
    public Guid ChatMemberId { get; private set; }
    public string MemberName { get; private set; }
    public bool IsCreator { get; private set; }

    [ForeignKey(nameof(ChatId))]
    public ChatEntity ChatEntity { get; private set; } = null!;

    private ChatMemberLink()
    {

    }

    public ChatMemberLink(Guid chatId, Guid chatMemberId, bool isCreator, string memberName)
    {
        ChatId = chatId;
        ChatMemberId = chatMemberId;
        IsCreator = isCreator;
        MemberName = memberName;
    }
}
