using ChatService.Application.Services;
using ChatService.Domain.Entities;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Profile.Application.Models.Profile;
using Profile.Contract;
using Profile.Domain.Entities;
using Shared.Models;
using Shared.Persistence;
using Shared.Services;
using Shared.Utils;
using Service = ChatService.Application.Services.ChatService;

namespace ChatServiceTests;

public sealed class ChatServiceTests
{
    private static readonly Guid OwnerId = Guid.Parse("30000000-0000-0000-0000-000000000001");
    private static readonly Guid MemberId = Guid.Parse("30000000-0000-0000-0000-000000000002");
    private static readonly Guid StrangerId = Guid.Parse("30000000-0000-0000-0000-000000000003");
    private static readonly DateTimeOffset Now = new(2026, 10, 23, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public async Task CreateChat_rejects_blank_title_before_requesting_profiles(string? title)
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateChat(new(title!, null, new(MemberId)));

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, x => x.Key == "title");
        Assert.Equal(0, fixture.Profiles.MyProfileCalls);
        Assert.Empty(fixture.Profiles.RequestedUsers);
        Assert.Empty(await fixture.Context.Set<ChatEntity>().ToListAsync());
    }

    [Fact]
    public async Task CreateChat_propagates_creator_profile_errors_without_saving()
    {
        await using var fixture = new Fixture();
        var error = new Error("ProfileUnavailable", "Cannot load creator");
        fixture.Profiles.MyProfile = Result<ProfileModel>.Failure(error);
        using var cancellation = new CancellationTokenSource();

        var result = await fixture.Service.CreateChat(new("Chat", null, new(MemberId)), cancellation.Token);

        Assert.True(result.IsFailure);
        Assert.Same(error, Assert.Single(result.Errors));
        Assert.Equal(cancellation.Token, fixture.Profiles.MyProfileToken);
        Assert.Empty(fixture.Profiles.RequestedUsers);
        Assert.Empty(await fixture.Context.Set<ChatEntity>().ToListAsync());
    }

    [Fact]
    public async Task CreateChat_rejects_missing_member_without_saving()
    {
        await using var fixture = new Fixture();
        fixture.Profiles.Profiles.Remove(MemberId);

        var result = await fixture.Service.CreateChat(new("Chat", null, new(MemberId)));

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, x => x.Key == "member");
        Assert.Equal(new[] { MemberId }, fixture.Profiles.RequestedUsers);
        Assert.Empty(await fixture.Context.Set<ChatEntity>().ToListAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public async Task CreateChat_saves_members_and_system_message_without_blank_user_message(string? message)
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateChat(new("New chat", message, new(MemberId)));

        Assert.True(result.IsSuccess);
        fixture.Context.ChangeTracker.Clear();
        var chat = await fixture.Context.Set<ChatEntity>()
            .Include(x => x.ChatMembers).Include(x => x.Messages).SingleAsync();
        Assert.Equal(result.Value.ChatId, chat.Id);
        Assert.NotEqual(Guid.Empty, chat.Id);
        Assert.Equal("New chat", chat.Title);
        Assert.Equal(Now, chat.CreatedAt);
        Assert.Equal(2, chat.ChatMembers.Count);
        Assert.All(chat.ChatMembers, x => Assert.Equal(chat.Id, x.ChatId));
        var creator = Assert.Single(chat.ChatMembers, x => x.ChatMemberId == OwnerId);
        Assert.True(creator.IsCreator);
        Assert.Equal("Owner", creator.MemberName);
        var member = Assert.Single(chat.ChatMembers, x => x.ChatMemberId == MemberId);
        Assert.False(member.IsCreator);
        Assert.Equal("Member", member.MemberName);
        var systemMessage = Assert.Single(chat.Messages);
        Assert.Equal(MessageType.TechMessage, systemMessage.MessageType);
        Assert.Equal(Guid.Empty, systemMessage.CreatorUserId);
        Assert.Equal(chat.Id, systemMessage.ChatId);
        Assert.Equal(Now, systemMessage.CreatedAt);
    }

    [Fact]
    public async Task CreateChat_trims_initial_message_and_preserves_system_message()
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateChat(new("Chat", "  Hello! \r\n", new(MemberId)));

        Assert.True(result.IsSuccess);
        fixture.Context.ChangeTracker.Clear();
        var messages = await fixture.Context.Set<ChatMessage>().ToListAsync();
        Assert.Equal(2, messages.Count);
        Assert.Single(messages, x => x.MessageType == MessageType.TechMessage);
        var message = Assert.Single(messages, x => x.MessageType == MessageType.UserTextMessage);
        Assert.Equal("Hello!", message.Text);
        Assert.Equal(result.Value.ChatId, message.ChatId);
        Assert.Equal(Now, message.CreatedAt);
    }

    [Fact]
    public async Task CreateChat_assigns_creator_as_initial_user_message_author()
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.CreateChat(new("Chat", "Hello", new(MemberId)));

        Assert.True(result.IsSuccess);
        fixture.Context.ChangeTracker.Clear();
        var message = await fixture.Context.Set<ChatMessage>()
            .SingleAsync(x => x.MessageType == MessageType.UserTextMessage);
        Assert.Equal(OwnerId, message.CreatorUserId);
    }

    [Theory]
    [InlineData(-1, 20)]
    [InlineData(0, 20)]
    [InlineData(1, -1)]
    public async Task GetUserChatListPaged_rejects_invalid_pagination(int page, int pageSize)
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.GetUserChatListPaged(page, pageSize);

        Assert.True(result.IsFailure);
        Assert.Equal(0, fixture.CurrentUser.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task GetUserChatListPaged_accepts_zero_page_size_and_returns_no_items(int count)
    {
        await using var fixture = new Fixture();
        for (var i = 0; i < count; i++)
            fixture.Context.Add(CreateChat($"Chat {i}", Now.AddMinutes(i), OwnerId, MemberId));
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetUserChatListPaged(1, 0);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value.Items);
        Assert.Equal(0, result.Value.PageSize);
        Assert.Equal(1, result.Value.Page);
    }

    [Theory]
    [InlineData(0, 20, 1, 0, 0)]
    [InlineData(1, 20, 1, 1, 1)]
    [InlineData(20, 20, 1, 1, 20)]
    [InlineData(21, 20, 1, 2, 20)]
    [InlineData(41, 20, 2, 3, 20)]
    [InlineData(41, 20, 3, 3, 1)]
    [InlineData(41, 20, 4, 3, 0)]
    public async Task GetUserChatListPaged_calculates_total_pages(int count, int size, int page, int expectedPages, int expectedItems)
    {
        await using var fixture = new Fixture();
        for (var i = 0; i < count; i++)
            fixture.Context.Add(CreateChat($"Chat {i}", Now.AddMinutes(i), OwnerId, MemberId));
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetUserChatListPaged(page, size);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedItems, result.Value.Items.Count);
        Assert.Equal(expectedPages, result.Value.TotalPageCount);
        Assert.Equal(size, result.Value.PageSize);
        Assert.Equal(page, result.Value.Page);
    }

    [Fact]
    public async Task GetUserChatListPaged_filters_by_membership_and_pages_by_last_message_time()
    {
        await using var fixture = new Fixture();
        var oldest = CreateChat("Old", Now, OwnerId, MemberId);
        var middle = CreateChat("Middle", Now.AddMinutes(1), OwnerId, MemberId);
        var active = CreateChat("Active", Now.AddDays(-1), OwnerId, MemberId);
        active.Messages.Add(ChatMessage.CreateUserMessage(Guid.NewGuid(), OwnerId, Now.AddMinutes(2), active.Id, "Latest", []).Value);
        fixture.Context.AddRange(oldest, middle, active,
            CreateChat("Foreign", Now.AddDays(1), MemberId, StrangerId));
        await fixture.SaveSeedAsync();

        var first = await fixture.Service.GetUserChatListPaged(1, 2);
        var second = await fixture.Service.GetUserChatListPaged(2, 2);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(new[] { active.Id, middle.Id }, first.Value.Items.Select(x => x.Id));
        Assert.Equal(oldest.Id, Assert.Single(second.Value.Items).Id);
        Assert.Equal("Latest", first.Value.Items[0].LastMessage.Text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetUserChatListPaged_reports_read_state_for_current_user(bool readByCurrentUser)
    {
        await using var fixture = new Fixture();
        var chat = CreateChat("Chat", Now, OwnerId, MemberId);
        var message = ChatMessage.CreateUserMessage(Guid.NewGuid(), MemberId, Now.AddMinutes(1), chat.Id, "Hello", []).Value;
        if (readByCurrentUser)
            message.MessageReader.Add(new(message.Id, OwnerId, Now.AddMinutes(2)));
        chat.Messages.Add(message);
        fixture.Context.Add(chat);
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetUserChatListPaged(1, 20);

        Assert.True(result.IsSuccess);
        var item = Assert.Single(result.Value.Items);
        Assert.Equal(message.Id, item.LastMessage.Id);
        Assert.Equal(readByCurrentUser, item.LastMessage.IsViewed);
    }

    [Fact]
    public async Task GetUserChatListPaged_excludes_deleted_messages()
    {
        await using var fixture = new Fixture();
        var chat = CreateChat("Chat", Now, OwnerId, MemberId);
        var deleted = ChatMessage.CreateUserMessage(Guid.NewGuid(), OwnerId,Now.AddMinutes(1), chat.Id, "Deleted", []).Value;
        chat.Messages.Add(deleted);
        fixture.Context.Add(chat);
        fixture.Context.Entry(deleted).Property(x => x.IsDelete).CurrentValue = true;
        var systemId = chat.Messages.Single(x => x.MessageType == MessageType.TechMessage).Id;
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetUserChatListPaged(1, 20);

        Assert.True(result.IsSuccess);
        Assert.Equal(systemId, Assert.Single(result.Value.Items).LastMessage.Id);
    }

    [Fact]
    public async Task GetChatItem_denies_foreign_chat_even_when_user_has_another_chat()
    {
        await using var fixture = new Fixture();
        var foreign = CreateChat("Foreign", Now, MemberId, StrangerId);
        fixture.Context.AddRange(foreign, CreateChat("Own", Now, OwnerId, MemberId));
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetChatItem(foreign.Id);

        Assert.True(result.IsFailure);
        Assert.Contains(result.Errors, x => x.Key == "id");
        Assert.Empty(fixture.Profiles.RequestedUsers);
    }

    [Fact]
    public async Task GetChatItem_denies_unknown_chat_without_requesting_profiles()
    {
        await using var fixture = new Fixture();

        var result = await fixture.Service.GetChatItem(Guid.NewGuid());

        Assert.True(result.IsFailure);
        Assert.Empty(fixture.Profiles.RequestedUsers);
    }

    [Fact]
    public async Task GetChatItem_returns_member_profiles_for_authorized_user()
    {
        await using var fixture = new Fixture();
        var chat = CreateChat("Private chat", Now, OwnerId, MemberId);
        fixture.Context.Add(chat);
        await fixture.SaveSeedAsync();

        var result = await fixture.Service.GetChatItem(chat.Id);

        Assert.True(result.IsSuccess);
        Assert.Equal("Private chat", result.Value.Title);
        Assert.Equal(2, result.Value.MembersCount);
        Assert.Equal(2, result.Value.Members.Count);
        foreach (var member in result.Value.Members)
        {
            var profile = fixture.Profiles.Profiles[member.UserId];
            Assert.Equal(profile.Name, member.Name);
            Assert.Equal(profile.PhotoUrl, member.PhotoUrl);
            Assert.Equal(profile.ProfileState, member.ProfileState);
        }
        Assert.Equal(new[] { OwnerId, MemberId }.Order(), fixture.Profiles.RequestedUsers.Order());
    }

    private static ChatEntity CreateChat(string title, DateTimeOffset createdAt, Guid creator, Guid member) =>
        ChatEntity.Create(new GuidService(), title, createdAt,
            [new(creator, true, "Creator"), new(member, false, "Member")]).Value;

    private static ProfileModel Profile(Guid userId, string name) => new()
    {
        Id = userId == OwnerId ? 1 : 2,
        UserId = userId,
        Name = name,
        PhotoUrl = $"/{userId}.png",
        ProfileState = ProfileState.Active,
        CreatedAt = Now
    };

    private sealed class Fixture : IAsyncDisposable
    {
        public ChatTestDbContext Context { get; } = new();
        public StubProfiles Profiles { get; } = new();
        public StubCurrentUser CurrentUser { get; } = new();
        public Service Service { get; }

        public Fixture()
        {
            var repository = new DefaultRepository<ChatTestDbContext, IChatEntity>(
                new DefaultReadRepository<ChatTestDbContext, IChatEntity>(Context),
                new DefaultWriteRepository<ChatTestDbContext, IChatEntity>(Context));
            Service = new(CurrentUser, repository, Profiles, new GuidService(), new FixedClock());
        }

        public async Task SaveSeedAsync()
        {
            await Context.SaveChangesAsync();
            Context.ChangeTracker.Clear();
        }

        public ValueTask DisposeAsync() => Context.DisposeAsync();
    }

    // There is no production ChatDbContext yet; configure only the relationships used by these scenarios.
    private sealed class ChatTestDbContext() : BaseDbContext(
        new DbContextOptionsBuilder().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options)
    {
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

    private sealed class StubCurrentUser : ICurrentUserService
    {
        public int Calls { get; private set; }

        public Task<UserModel> GetCurrentUserAsync()
        {
            Calls++;
            return Task.FromResult(new UserModel(OwnerId, "owner", null, Guid.Empty, []));
        }
    }

    private sealed class FixedClock : IDateTimeManager
    {
        public DateTimeOffset UtcNow() => Now;
    }

    private sealed class StubProfiles : IProfileContractService
    {
        public Dictionary<Guid, ProfileModel> Profiles { get; } = new()
        {
            [OwnerId] = Profile(OwnerId, "Owner"),
            [MemberId] = Profile(MemberId, "Member")
        };
        public Result<ProfileModel> MyProfile { get; set; } = Result<ProfileModel>.Success(Profile(OwnerId, "Owner"));
        public int MyProfileCalls { get; private set; }
        public CancellationToken MyProfileToken { get; private set; }
        public List<Guid> RequestedUsers { get; } = [];

        public Task<ProfileModel> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            RequestedUsers.Add(userId);
            return Task.FromResult(Profiles.GetValueOrDefault(userId)!);
        }

        public Task<Result<ProfileModel>> GetMyProfileAsync(CancellationToken cancellationToken = default)
        {
            MyProfileCalls++;
            MyProfileToken = cancellationToken;
            return Task.FromResult(MyProfile);
        }

        public Task<Result<ProfileModel>> UpdateProfileAsync(long profileId, Guid userId, string name,
            IFormFile? profilePicture, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
