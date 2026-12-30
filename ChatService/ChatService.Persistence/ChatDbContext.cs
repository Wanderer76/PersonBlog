using ChatService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Shared.Persistence;

namespace ChatService.Persistence;

public class ChatDbContext : BaseDbContext
{
    public DbSet<ChatEntity> ChatEntities { get; set; }
    public DbSet<ChatMemberLink> ChatMemberLinks { get; set; }
    public DbSet<ChatMessage> ChatMessages { get; set; }
    public DbSet<MessageFile> MessageFiles { get; set; }
    public DbSet<MessageReader> MessageReader { get; set; }

    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("Chat");

        {
            var entity = modelBuilder.Entity<ChatMemberLink>();
            entity.HasKey(x => new { x.ChatId, x.ChatMemberId });
        }

        {
            var entity = modelBuilder.Entity<MessageReader>();
            entity.HasKey(x => new { x.MessageId, x.UserId });
        }
    }

}
