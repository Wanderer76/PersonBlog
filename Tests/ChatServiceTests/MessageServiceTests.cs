using ChatService.Application.Interfaces;
using ChatService.Application.Services;
using ChatService.Domain.Entities;
using Infrastructure.Models;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Shared.Models;
using Shared.Persistence;
using Shared.Services;

namespace ChatServiceTests;

public sealed class MessageServiceTests
{
    private static readonly Guid UserId = Guid.Parse("40000000-0000-0000-0000-000000000001");
    private static readonly Guid OtherUserId = Guid.Parse("40000000-0000-0000-0000-000000000002");
    private static readonly Guid ChatId = Guid.Parse("40000000-0000-0000-0000-000000000003");
    private static readonly Guid MessageId = Guid.Parse("40000000-0000-0000-0000-000000000004");
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Denied_access_returns_error_without_reading_user_or_saving(bool create)
    {
        await using var fixture = new Fixture();
        fixture.Access.Allowed = false;
        using var cancellation = new CancellationTokenSource();

        var errors = create
            ? (await fixture.Service.CreateMessage(new(ChatId, "Hello", []), cancellation.Token)).Errors
            : (await fixture.Service.GetChatMessagesPagedAsync(ChatId, new(1, 10, Direction.Desc), cancellation.Token)).Errors;

        var error = Assert.Single(errors);
        Assert.Equal("chatId", error.Key);
        Assert.Equal("NoAccess", error.Message);
        Assert.Equal((ChatId, cancellation.Token), Assert.Single(fixture.Access.Calls));
        Assert.Equal(0, fixture.CurrentUser.Calls);
        Assert.Equal(0, fixture.Context.SaveCalls);
        Assert.Empty(fixture.Storage.Calls);
        Assert.Empty(await fixture.Context.Set<ChatMessage>().ToListAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t\r\n ")]
    public async Task CreateMessage_rejects_empty_content_without_saving(string? text)
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateMessage(new(ChatId, text, []));

        Assert.True(result.IsFailure);
        var error = Assert.Single(result.Errors);
        Assert.Equal("text", error.Key);
        Assert.Equal("Сообщение должно содержать текст или вложение", error.Message);
        Assert.Equal(0, fixture.Context.SaveCalls);
        Assert.Empty(fixture.Storage.Calls);
        Assert.Empty(fixture.Context.ChangeTracker.Entries<ChatMessage>());
        Assert.Empty(await fixture.Context.Set<ChatMessage>().ToListAsync());
    }

    [Fact]
    public async Task CreateMessage_saves_text_author_timestamp_and_initial_reader()
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateMessage(new(ChatId, "Hello", []));

        Assert.True(result.IsSuccess);
        Assert.Equal(MessageId, result.Value.Id);
        Assert.Equal("Hello", result.Value.Text);
        Assert.Equal(Now, result.Value.CreatedAt);
        Assert.True(result.Value.IsViewed);
        Assert.Empty(result.Value.Files);
        Assert.Equal(1, fixture.Context.SaveCalls);
        fixture.Context.ChangeTracker.Clear();
        var message = await fixture.Context.Set<ChatMessage>().Include(x => x.MessageReader).SingleAsync();
        Assert.Equal(MessageId, message.Id);
        Assert.Equal(ChatId, message.ChatId);
        Assert.Equal(UserId, message.CreatorUserId);
        Assert.Equal("Hello", message.Text);
        Assert.Equal(Now, message.CreatedAt);
        var reader = Assert.Single(message.MessageReader);
        Assert.Equal(UserId, reader.UserId);
        Assert.Equal(MessageId, reader.MessageId);
        Assert.Equal(Now, reader.CreatedAt);
        Assert.Empty(fixture.Storage.Calls);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Caption")]
    public async Task CreateMessage_uploads_and_saves_all_files_with_optional_text(string? text)
    {
        await using var fixture = new Fixture();
        using var first = Upload("first");
        using var second = Upload("second");
        using var cancellation = new CancellationTokenSource();

        var result = await fixture.Service.CreateMessage(new(ChatId, text, [first, second]), cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal((ChatId, cancellation.Token), Assert.Single(fixture.Access.Calls));
        Assert.Equal(new[] { first, second }, fixture.Storage.Calls.Select(x => x.File));
        Assert.All(fixture.Storage.Calls, call =>
        {
            Assert.Equal(ChatId, call.ChatId);
            Assert.Equal(MessageId, call.MessageId);
            Assert.Equal(cancellation.Token, call.Token);
        });
        Assert.Equal(text, result.Value.Text);
        Assert.True(result.Value.IsViewed);
        Assert.Equal(fixture.Storage.Files.Select(x => x.Id), result.Value.Files.Select(x => x.Id));
        fixture.Context.ChangeTracker.Clear();
        var message = await fixture.Context.Set<ChatMessage>().Include(x => x.MessageFiles).SingleAsync();
        Assert.Equal(text, message.Text);
        Assert.Equal(2, message.MessageFiles.Count);
        foreach (var expected in fixture.Storage.Files)
        {
            var actual = Assert.Single(message.MessageFiles, x => x.Id == expected.Id);
            Assert.Equal(MessageId, actual.MessageId);
            AssertMetadata(expected, actual);
            AssertMetadata(expected, Assert.Single(result.Value.Files, x => x.Id == expected.Id));
        }
    }

    [Fact]
    public async Task CreateMessage_removes_uploaded_files_and_does_not_persist_message_when_upload_fails()
    {
        await using var fixture = new Fixture();
        using var first = Upload("first");
        using var second = Upload("second");
        var failure = new IOException("Storage unavailable");
        fixture.Storage.FailureOnCall = 2;
        fixture.Storage.Failure = failure;

        var result = await fixture.Service.CreateMessage(new(ChatId, "Hello", [first, second]));

        Assert.True(result.IsFailure);
        Assert.Single(result.Errors);
        Assert.Equal(2, fixture.Storage.Calls.Count);
        var removal = Assert.Single(fixture.Storage.RemoveCalls);
        Assert.Equal(ChatId, removal.ChatId);
        Assert.Equal("stored/first", removal.ObjectName);
        Assert.Equal(0, fixture.Context.SaveCalls);
        Assert.Empty(await fixture.Context.Set<ChatMessage>().ToListAsync());
        Assert.Empty(fixture.Context.ChangeTracker.Entries<ChatMessage>());
        Assert.Empty(fixture.Storage.Files);
    }

    [Fact]
    public async Task CreateMessage_removes_uploaded_files_when_saving_fails()
    {
        await using var fixture = new Fixture();
        using var first = Upload("first");
        using var second = Upload("second");
        var failure = new DbUpdateException("Database unavailable");
        fixture.Context.SaveFailure = failure;

        var result = await fixture.Service.CreateMessage(new(ChatId, "Hello", [first, second]));

        Assert.True(result.IsFailure);
        Assert.Single(result.Errors);
        Assert.Equal(2, fixture.Storage.Calls.Count);
        Assert.Equal(new[] { "stored/first", "stored/second" },
            fixture.Storage.RemoveCalls.Select(x => x.ObjectName));
        Assert.All(fixture.Storage.RemoveCalls, call => Assert.Equal(ChatId, call.ChatId));
        Assert.Equal(1, fixture.Context.SaveCalls);
        Assert.Empty(await fixture.Context.Set<ChatMessage>().ToListAsync());
        Assert.Empty(await fixture.Context.Set<MessageFile>().ToListAsync());
        Assert.Empty(fixture.Storage.Files);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Chat_access_depends_on_chat_deletion_even_when_membership_is_preserved(bool deleted, bool create)
    {
        await using var fixture = new Fixture(useRealAccess: true);
        var chat = ChatEntity.Create(new GuidService(), "Chat", Now,
            [new(UserId, true, "Owner"), new(OtherUserId, false, "Member")]).Value;
        fixture.Context.Add(chat);
        fixture.Context.Entry(chat).Property(x => x.IsDelete).CurrentValue = deleted;
        fixture.Context.Entry(chat).Property(x => x.DeleteDateTime).CurrentValue = deleted ? Now.AddMinutes(1) : null;
        await fixture.SaveSeedAsync();
        Assert.True(await fixture.Context.Set<ChatMemberLink>()
            .AnyAsync(x => x.ChatId == chat.Id && x.ChatMemberId == UserId));
        var messageCount = await fixture.Context.Set<ChatMessage>().CountAsync();
        using var file = Upload("attachment");

        if (create)
        {
            var result = await fixture.Service.CreateMessage(new(chat.Id, "Hello", [file]));
            Assert.Equal(!deleted, result.IsSuccess);
            if (deleted)
            {
                var error = Assert.Single(result.Errors);
                Assert.Equal("chatId", error.Key);
                Assert.Equal("NoAccess", error.Message);
            }
        }
        else
        {
            var result = await fixture.Service.GetChatMessagesPagedAsync(chat.Id, new(1, 10, Direction.Desc));
            Assert.Equal(!deleted, result.IsSuccess);
            if (deleted)
            {
                var error = Assert.Single(result.Errors);
                Assert.Equal("chatId", error.Key);
                Assert.Equal("NoAccess", error.Message);
            }
            else
                Assert.Equal(messageCount, result.Value.TotalPostsCount);
        }

        var shouldSave = create && !deleted;
        Assert.Equal(shouldSave ? 1 : 0, fixture.Context.SaveCalls);
        Assert.Equal(shouldSave ? 1 : 0, fixture.Storage.Calls.Count);
        Assert.Equal(messageCount + (shouldSave ? 1 : 0), await fixture.Context.Set<ChatMessage>().CountAsync());
    }

    [Theory]
    [InlineData(0, 1, 2, 0)]
    [InlineData(5, 1, 2, 2)]
    [InlineData(5, 2, 2, 2)]
    [InlineData(5, 3, 2, 1)]
    [InlineData(5, 4, 2, 0)]
    [InlineData(5, 1, 0, 0)]
    public async Task GetChatMessagesPagedAsync_returns_requested_page_in_newest_first_order(
        int count, int page, int size, int expectedCount)
    {
        await using var fixture = new Fixture();
        var messages = Enumerable.Range(0, count)
            .Select(i => Message(ChatId, Now.AddMinutes(i))).ToList();
        fixture.Context.AddRange(messages);
        await fixture.SaveSeedAsync();
        using var cancellation = new CancellationTokenSource();

        var result = await fixture.Service.GetChatMessagesPagedAsync(ChatId, new(page, size, Direction.Desc), cancellation.Token);

        Assert.True(result.IsSuccess);
        Assert.Equal((ChatId, cancellation.Token), Assert.Single(fixture.Access.Calls));
        Assert.Equal(count, result.Value.TotalPostsCount);
        Assert.Equal(size, result.Value.PageSize);
        Assert.Equal(expectedCount, result.Value.Items.Count);
        Assert.Equal(messages.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size).Select(x => x.Id),
            result.Value.Items.Select(x => x.Id));
        if (size > 0)
            Assert.Equal((int)Math.Ceiling((double)count / size), result.Value.TotalPageCount);
    }

    [Fact]
    public async Task GetChatMessagesPagedAsync_excludes_deleted_messages_and_other_chats_from_items_and_count()
    {
        await using var fixture = new Fixture();
        var visible = Message(ChatId, Now);
        var deleted = Message(ChatId, Now.AddMinutes(1));
        fixture.Context.AddRange(visible, deleted, Message(Guid.NewGuid(), Now.AddMinutes(2)));
        fixture.Context.Entry(deleted).Property(x => x.IsDelete).CurrentValue = true;
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetChatMessagesPagedAsync(ChatId, new(1, 10, Direction.Desc));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalPostsCount);
        Assert.Equal(visible.Id, Assert.Single(result.Value.Items).Id);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetChatMessagesPagedAsync_maps_read_state_and_only_active_files(bool readByCurrentUser)
    {
        await using var fixture = new Fixture();
        var message = Message(ChatId, Now);
        if (readByCurrentUser)
            message.MessageReader.Add(new(message.Id, UserId, Now.AddMinutes(1)));
        var active = StoredFile(message.Id, "active");
        var deleted = StoredFile(message.Id, "deleted");
        message.MessageFiles.AddRange([active, deleted]);
        fixture.Context.Add(message);
        fixture.Context.Entry(deleted).Property(x => x.IsDelete).CurrentValue = true;
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetChatMessagesPagedAsync(ChatId, new(1, 10, Direction.Desc));

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value.Items);
        Assert.Equal(message.Id, item.Id);
        Assert.Equal(message.Text, item.Text);
        Assert.Equal(Now, item.CreatedAt);
        Assert.Equal(readByCurrentUser, item.IsViewed);
        AssertMetadata(active, Assert.Single(item.Files));
    }

    private static ChatMessage Message(Guid chatId, DateTimeOffset createdAt) =>
        ChatMessage.CreateUserMessage(Guid.NewGuid(), OtherUserId, createdAt, chatId, "Message", []).Value;

    private static FileMetadataModel Upload(string name) => new()
    {
        Name = name, FileName = $"{name}.txt", FileExtension = ".txt",
        ContentType = "text/plain", Length = 3, ContentStream = new MemoryStream([1, 2, 3])
    };

    private static MessageFile StoredFile(Guid messageId, string name) => new()
    {
        Id = Guid.NewGuid(), MessageId = messageId, Name = name, FileExtension = ".txt",
        ContentType = "text/plain", Length = 3, CreatedAt = Now, ObjectName = $"stored/{name}"
    };

    private static void AssertMetadata(BaseFileMetadataEntity expected, BaseFileMetadataEntity actual)
    {
        Assert.Equal(expected.Id, actual.Id);
        Assert.Equal(expected.Name, actual.Name);
        Assert.Equal(expected.FileExtension, actual.FileExtension);
        Assert.Equal(expected.ContentType, actual.ContentType);
        Assert.Equal(expected.Length, actual.Length);
        Assert.Equal(expected.CreatedAt, actual.CreatedAt);
        Assert.Equal(expected.ObjectName, actual.ObjectName);
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public MessageTestDbContext Context { get; } = new();
        public StubAccess Access { get; } = new();
        public StubCurrentUser CurrentUser { get; } = new();
        public StubStorage Storage { get; } = new();
        public MessageService Service { get; }

        public Fixture(bool useRealAccess = false)
        {
            var repository = new DefaultRepository<MessageTestDbContext, IChatEntity>(
                new DefaultReadRepository<MessageTestDbContext, IChatEntity>(Context),
                new DefaultWriteRepository<MessageTestDbContext, IChatEntity>(Context));
            IHasCurrentUserChat access = useRealAccess ? new HasCurrentUserChat(CurrentUser, repository) : Access;
            Service = new(new FixedGuid(), new FixedClock(), CurrentUser, repository, access, Storage);
        }

        public async Task SaveSeedAsync()
        {
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
            Context.SaveCalls = 0;
        }

        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }

    private sealed class MessageTestDbContext() : BaseDbContext(
        new DbContextOptionsBuilder().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options)
    {
        public int SaveCalls { get; set; }
        public DbUpdateException? SaveFailure { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveCalls++;
            if (SaveFailure is not null)
                throw SaveFailure;
            return base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ChatEntity>().HasKey(x => x.Id);
            modelBuilder.Entity<ChatMemberLink>().HasKey(x => new { x.ChatId, x.ChatMemberId });
            modelBuilder.Entity<ChatEntity>().HasMany(x => x.ChatMembers)
                .WithOne(x => x.ChatEntity).HasForeignKey(x => x.ChatId);
            modelBuilder.Entity<ChatEntity>().HasMany(x => x.Messages)
                .WithOne(x => x.ChatEntity).HasForeignKey(x => x.ChatId);
            modelBuilder.Entity<MessageReader>().HasKey(x => new { x.MessageId, x.UserId });
            modelBuilder.Entity<ChatMessage>().HasMany(x => x.MessageReader)
                .WithOne(x => x.Message).HasForeignKey(x => x.MessageId);
            modelBuilder.Entity<ChatMessage>().HasMany(x => x.MessageFiles)
                .WithOne(x => x.Message).HasForeignKey(x => x.MessageId);
        }
    }

    private sealed class StubAccess : IHasCurrentUserChat
    {
        public bool Allowed { get; set; } = true;
        public List<(Guid ChatId, CancellationToken Token)> Calls { get; } = [];

        public ValueTask<bool> CheckAsync(Guid chatId, CancellationToken cancellationToken = default)
        {
            Calls.Add((chatId, cancellationToken));
            return ValueTask.FromResult(Allowed);
        }
    }

    private sealed class StubCurrentUser : ICurrentUserService
    {
        public int Calls { get; private set; }

        public Task<UserModel> GetCurrentUserAsync()
        {
            Calls++;
            return Task.FromResult(new UserModel(UserId, "user", null, Guid.Empty, []));
        }
    }

    private sealed class FixedGuid : IGuidManager
    {
        public Guid GetNewGuid() => MessageId;
    }

    private sealed class FixedClock : IDateTimeManager
    {
        public DateTimeOffset UtcNow() => Now;
    }

    private sealed class StubStorage : IChatFileStorage
    {
        public List<(Guid ChatId, Guid MessageId, FileMetadataModel File, CancellationToken Token)> Calls { get; } = [];
        public List<(Guid ChatId, string ObjectName, CancellationToken Token)> RemoveCalls { get; } = [];
        public List<MessageFile> Files { get; } = [];
        public int? FailureOnCall { get; set; }
        public IOException? Failure { get; set; }

        public Task<MessageFile> PutFileAsync(Guid chatId, Guid messageId, FileMetadataModel file, CancellationToken cancellationToken = default)
        {
            Calls.Add((chatId, messageId, file, cancellationToken));
            if (Calls.Count == FailureOnCall)
                throw Failure!;
            var stored = StoredFile(messageId, file.Name);
            Files.Add(stored);
            return Task.FromResult(stored);
        }

        public Task RemoveFileAsync(Guid chatId, string objectName, CancellationToken cancellationToken = default)
        {
            RemoveCalls.Add((chatId, objectName, cancellationToken));
            Files.RemoveAll(file => file.ObjectName == objectName &&
                Calls.Any(call => call.ChatId == chatId && call.MessageId == file.MessageId));
            return Task.CompletedTask;
        }
    }
}
