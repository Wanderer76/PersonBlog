using Authentication.Contract.Constants;
using Authentication.Contract.Events;
using Authentication.Domain.Entities;
using Authentication.Service;
using Authentication.Service.Models;
using Authentication.Service.Models.Options;
using Authentication.Service.Service;
using Authentication.Service.Service.Implementation;
using Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MockQueryable.Moq;
using Moq;
using Shared;
using Shared.Models;
using Shared.Persistence;
using Shared.Services;
using Shared.Utils;
using System.Reflection;
using System.Text.Json;

namespace AuthTests;

public class AuthenticationTest
{
    private static readonly DateTimeOffset Now = new(2026, 8, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid RegisteredUserId = Guid.Parse("4dbb264c-3300-4bd1-ae1b-604b5283c2ca");

    private readonly Mock<IReadWriteRepository<IAuthEntity>> _repoMock = new();
    private readonly Mock<ITokenService> _tokenServiceMock = new();
    private readonly Mock<ICurrentUserService> _userSessionMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();
    private readonly DefaultAuthService _authService;

    public AuthenticationTest()
    {
        _authService = new DefaultAuthService(
            _repoMock.Object,
            _tokenServiceMock.Object,
            _userSessionMock.Object,
            _cacheServiceMock.Object,
            Mock.Of<IDateTimeManager>(x => x.UtcNow() == Now),
            Mock.Of<IGuidManager>(x => x.GetNewGuid() == RegisteredUserId));
    }

    [Fact]
    public void AddAuthServices_ResolvesAuthService()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_repoMock.Object);
        services.AddSingleton(_userSessionMock.Object);
        services.AddSingleton(_cacheServiceMock.Object);
        services.AddSingleton(Mock.Of<IJwtTokenService>());
        services.AddAuthServices(new TokenOptions(15, 60));

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<DefaultAuthService>(scope.ServiceProvider.GetRequiredService<IAuthService>());
    }

    [Fact]
    public async Task Authenticate_Fails_IfUserNotFound()
    {
        // Arrange
        var users = new List<AppUser>().BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);

        // Act
        var result = await _authService.Authenticate(new LoginPasswordModel("notfound", "pass"));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        Assert.Contains("Пользователь не найден", result.Errors.First().Message);
    }

    [Fact]
    public async Task Authenticate_Fails_IfPasswordInvalid()
    {
        // Arrange
        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Login = "test",
            Password = PasswordHasher.GetHash("correct"),
            AppUserRoles = new List<AppUserRole>(),
            UserContexts = new List<UserContext>()
        };
        var users = new List<AppUser> { user }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);
        _repoMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _authService.Authenticate(new LoginPasswordModel("test", "wrong"));

        // Assert
        Assert.False(result.IsSuccess);
        Assert.NotEmpty(result.Errors);
        Assert.Contains("Неверный логин/пароль", result.Errors.First().Message);
    }

    [Fact]
    public async Task Authenticate_Succeeds_WithValidCredentials()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var blogId = Guid.NewGuid();
        var user = new AppUser
        {
            Id = userId,
            Login = "test",
            Password = PasswordHasher.GetHash("correct"),
            AppUserRoles = [new() { AppUserId = userId, UserRoleId = Roles.UserRoleId }],
            UserContexts =
            [
                new(userId, UserContextTypes.Artist, Guid.NewGuid()),
                new(userId, UserContextTypes.Blog, blogId)
            ]
        };
        var users = new List<AppUser> { user }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);
        _repoMock.Setup(x => x.Get<Client>()).Returns(
            new List<Client> { CreateClient("blog", "https://client.example/callback") }
                .BuildMockDbSet().Object);
        _repoMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);
        AuthCode? cachedCode = null;
        _cacheServiceMock.Setup(x => x.SetCachedDataAsync(
                It.IsAny<ICacheKey>(),
                It.IsAny<AuthCode>(),
                It.IsAny<TimeSpan>()))
            .Callback<ICacheKey, AuthCode, TimeSpan>((_, value, _) => cachedCode = value)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _authService.Authenticate(new LoginPasswordModel("test", "correct")
        {
            ClientId = "blog",
            RedirectUrl = "https://client.example/callback"
        });

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Value.AuthCode));
        Assert.NotNull(cachedCode);
        Assert.Equal(result.Value.AuthCode, cachedCode.Code);
        Assert.Equal(userId, cachedCode.UserId);
        Assert.Equal("blog", cachedCode.ClientId);
        Assert.Equal(Now.UtcDateTime.AddMinutes(10), cachedCode.ExpiresAt);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        _cacheServiceMock.Verify(x => x.SetCachedDataAsync(
            It.Is<ICacheKey>(key => key.GetKey() == AuthCode.GetCacheKey(cachedCode.Code).GetKey()),
            cachedCode,
            TimeSpan.FromMinutes(10)), Times.Once);
        _cacheServiceMock.Verify(x => x.SetCachedDataAsync(
            It.Is<SessionKey>(key => key.GetKey() == new SessionKey(userId).GetKey()),
            It.Is<UserModel>(session => session.UserId == userId && session.UserName == user.Login &&
                session.ContextType == UserContextTypes.Blog && session.ContextId == blogId &&
                session.Roles.SequenceEqual(new[] { Roles.UserRoleId })),
            TimeSpan.FromMinutes(10)), Times.Once);
    }

    [Theory]
    [InlineData("unknown", "https://client.example/callback")]
    [InlineData("blog", "https://client.example/callback/")]
    public async Task Authenticate_RejectsUnregisteredClientOrRedirect(string clientId, string redirectUrl)
    {
        var user = new AppUser { Login = "test", Password = PasswordHasher.GetHash("correct") };
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(new List<AppUser> { user }.BuildMockDbSet().Object);
        _repoMock.Setup(x => x.Get<Client>()).Returns(
            new List<Client> { CreateClient("blog", "https://client.example/callback") }.BuildMockDbSet().Object);

        var result = await _authService.Authenticate(new LoginPasswordModel(user.Login, "correct")
        {
            ClientId = clientId,
            RedirectUrl = redirectUrl
        });

        Assert.True(result.IsFailure);
        Assert.Equal("invalid_request", Assert.Single(result.Errors).Key);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Never);
        Assert.Empty(_cacheServiceMock.Invocations);
    }

    private static Client CreateClient(string clientId, string redirectUri)
    {
        var constructor = typeof(Client).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            Type.EmptyTypes,
            modifiers: null)!;
        var client = (Client)constructor.Invoke(null);
        typeof(Client).GetProperty(nameof(Client.ClientId))!.SetValue(client, clientId);
        typeof(Client).GetProperty(nameof(Client.RedirectUri))!.SetValue(client, redirectUri);
        return client;
    }

    [Fact]
    public async Task Register_Fails_IfUserExists()
    {
        // Arrange
        var users = new List<AppUser> { new AppUser { Login = "existing" } }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);

        // Act
        var result = await _authService.Register(new RegisterRequest
        {
            Login = "existing",
            Password = "112312",
            PasswordConfirm = "112312",
            UserName = "test"
        });

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Пользователь с таким логином уже существует", result.Errors.First().Message);
        _repoMock.Verify(x => x.Add(It.IsAny<IAuthEntity>()), Times.Never);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    public async Task Register_CreatesUser_Successfully()
    {
        // Arrange
        var userList = new List<AppUser>();
        var eventList = new List<AuthEvent>();
        var users = userList.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);

        var regModel = new RegisterRequest
        {
            Login = "newuser",
            Password = "pass",
            PasswordConfirm = "pass",
            UserName = "test",
        };

        _repoMock.Setup(x => x.Add(It.IsAny<IAuthEntity>()))
            .Callback((IAuthEntity entity) =>
            {
                if (entity is AppUser user)
                {
                    userList.Add(user);
                }
                else if (entity is AuthEvent authEvent)
                {
                    eventList.Add(authEvent);
                }
            });

        _repoMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(1);

        // Act
        var result = await _authService.Register(regModel);

        // Assert
        Assert.True(result.IsSuccess);
        _repoMock.Verify(x => x.Add(It.IsAny<AppUser>()), Times.Once);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        var user = Assert.Single(userList);
        Assert.Equal(RegisteredUserId, user.Id);
        Assert.Equal(Now, user.CreatedAt);
        Assert.Equal(regModel.Login, user.Login);
        Assert.True(PasswordHasher.Validate(user.Password, regModel.Password));
        var role = Assert.Single(user.AppUserRoles);
        Assert.Equal(user.Id, role.AppUserId);
        Assert.Equal(Roles.UserRoleId, role.UserRoleId);
        var authEvent = Assert.Single(eventList);
        Assert.Equal(nameof(ProfileRegisterEvent), authEvent.EventType);
        var profile = Assert.IsType<ProfileRegisterEvent>(JsonSerializer.Deserialize<ProfileRegisterEvent>(authEvent.EventData));
        Assert.Equal(regModel.UserName, profile.Name);
        Assert.Equal(user.Login, profile.UserName);
        Assert.Equal(user.Id, profile.UserId);
        Assert.Equal(user.CreatedAt, profile.CreatedAt);
    }

    [Fact]
    public async Task Logout_RemovesSessionFromCache_IfUserIdPresent()
    {
        // Arrange
        var userId = Guid.NewGuid();
        _userSessionMock.Setup(x => x.GetCurrentUserAsync())
            .ReturnsAsync(new UserModel(userId, "test", null, Guid.Empty, []));

        var tokens = new List<Token>().BuildMockDbSet();
        _repoMock.Setup(x => x.Get<Token>()).Returns(tokens.Object);
        _cacheServiceMock.Setup(x => x.RemoveCachedDataAsync(It.IsAny<SessionKey>()))
            .Returns(Task.CompletedTask);

        // Act
        await _authService.Logout();

        // Assert
        _repoMock.Verify(x => x.Get<Token>(), Times.Once);
        _cacheServiceMock.Verify(x => x.RemoveCachedDataAsync(
            It.Is<SessionKey>(key => key.GetKey() == new SessionKey(userId).GetKey())), Times.Once);
    }

    [Fact]
    public async Task Logout_DoesNothing_IfNoUserId()
    {
        // Arrange
        _userSessionMock.Setup(x => x.GetCurrentUserAsync())
            .ReturnsAsync(UserModel.AnonymousUser());

        // Act
        await _authService.Logout();

        // Assert
        _repoMock.Verify(x => x.Get<Token>(), Times.Never);
        _cacheServiceMock.Verify(x => x.RemoveCachedDataAsync(It.IsAny<SessionKey>()), Times.Never);
    }

    [Fact]
    public async Task Refresh_Fails_IfTokenInvalid()
    {
        // Arrange
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("t"))
            .Returns(Result<TokenModel>.Failure(new Error("Invalid token")));

        // Act
        var result = await _authService.Refresh("t");

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Invalid token", Assert.Single(result.Errors).Message);
        _repoMock.Verify(x => x.Get<Token>(), Times.Never);
    }

    [Fact]
    public async Task Refresh_Fails_IfTokenNotRefresh()
    {
        // Arrange
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("t"))
            .Returns(Result<TokenModel>.Success(new TokenModel { Type = TokenTypes.Access, UserId = Guid.NewGuid() }));

        // Act
        var result = await _authService.Refresh("t");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("Не верный тип токена", result.Errors.First().Message);
        _repoMock.Verify(x => x.Get<Token>(), Times.Never);
    }

    [Theory]
    [InlineData(false, TokenTypes.Refresh, true, 60)]
    [InlineData(true, TokenTypes.Access, true, 60)]
    [InlineData(true, TokenTypes.Refresh, false, 60)]
    [InlineData(true, TokenTypes.Refresh, true, -1)]
    [InlineData(true, TokenTypes.Refresh, true, 0)]
    public async Task Refresh_Fails_IfStoredTokenDoesNotMatch(
        bool sameId, string storedType, bool sameUser, int secondsUntilStoredExpiry)
    {
        var userId = Guid.NewGuid();
        var tokenId = Guid.NewGuid();
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("refresh"))
            .Returns(Result<TokenModel>.Success(new TokenModel
            {
                Id = tokenId,
                Type = TokenTypes.Refresh,
                UserId = userId,
                ExpiredAt = Now.AddHours(1)
            }));
        var tokens = new List<Token>
        {
            new()
            {
                Id = sameId ? tokenId : Guid.NewGuid(),
                AppUserId = sameUser ? userId : Guid.NewGuid(),
                TokenType = storedType,
                ExpiredAt = Now.AddSeconds(secondsUntilStoredExpiry)
            }
        }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<Token>()).Returns(tokens.Object);

        var result = await _authService.Refresh("refresh");

        Assert.True(result.IsFailure);
        Assert.Equal("Время сессии закончено", Assert.Single(result.Errors).Message);
        _repoMock.Verify(x => x.Remove(It.IsAny<IAuthEntity>()), Times.Never);
        _tokenServiceMock.Verify(x => x.GenerateTokenAsync(It.IsAny<AppUser>()), Times.Never);
        Assert.Empty(_cacheServiceMock.Invocations);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Never);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task Refresh_Fails_IfJwtIsExpired(int secondsUntilExpiry)
    {
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("refresh"))
            .Returns(Result<TokenModel>.Success(new TokenModel
            {
                Id = Guid.NewGuid(),
                Type = TokenTypes.Refresh,
                UserId = Guid.NewGuid(),
                ExpiredAt = Now.AddSeconds(secondsUntilExpiry)
            }));

        var result = await _authService.Refresh("refresh");

        Assert.True(result.IsFailure);
        _repoMock.Verify(x => x.Get<Token>(), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refresh_OnlyReturnsNewTokens_WhenRotationIsSaved(bool alreadyConsumed)
    {
        // Arrange
        var userId = Guid.NewGuid();
        var tokenId = Guid.NewGuid();
        var expiry = Now.AddHours(1);
        var user = new AppUser
        {
            Id = userId,
            Login = "test",
            AppUserRoles = new List<AppUserRole>(),
            UserContexts = new List<UserContext>()
        };

        var users = new List<AppUser> { user }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUser>()).Returns(users.Object);

        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("t"))
            .Returns(Result<TokenModel>.Success(new TokenModel
            {
                Id = tokenId,
                Type = TokenTypes.Refresh,
                UserId = userId,
                ExpiredAt = expiry
            }));

        var issuedTokens = new AuthResponse { AccessToken = "new-access", RefreshToken = "new-refresh" };
        _tokenServiceMock.Setup(x => x.GenerateTokenAsync(user)).ReturnsAsync(issuedTokens);

        var storedToken = new Token { Id = tokenId, AppUserId = userId, TokenType = TokenTypes.Refresh, ExpiredAt = expiry };
        var tokens = new List<Token>
        {
            new() { Id = Guid.NewGuid(), AppUserId = userId, TokenType = TokenTypes.Refresh, ExpiredAt = expiry },
            storedToken
        }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<Token>()).Returns(tokens.Object);

        if (alreadyConsumed)
            _repoMock.Setup(x => x.SaveChangesAsync()).ThrowsAsync(new DbUpdateConcurrencyException());
        else
            _repoMock.Setup(x => x.SaveChangesAsync()).ReturnsAsync(3);

        // Act
        var result = await _authService.Refresh("t");

        // Assert
        _repoMock.Verify(x => x.Remove(storedToken), Times.Once);
        _repoMock.Verify(x => x.Remove(It.IsAny<IAuthEntity>()), Times.Once);
        _repoMock.Verify(x => x.SaveChangesAsync(), Times.Once);
        if (alreadyConsumed)
        {
            Assert.True(result.IsFailure);
            Assert.Equal("Время сессии закончено", Assert.Single(result.Errors).Message);
            Assert.Empty(_cacheServiceMock.Invocations);
            return;
        }

        Assert.True(result.IsSuccess);
        Assert.Equal(issuedTokens.AccessToken, result.Value.AccessToken);
        Assert.Equal(issuedTokens.RefreshToken, result.Value.RefreshToken);
        _cacheServiceMock.Verify(x => x.SetCachedDataAsync(
            It.Is<SessionKey>(key => key.GetKey() == new SessionKey(userId).GetKey()),
            It.Is<UserModel>(session => session.UserId == userId && session.UserName == user.Login),
            TimeSpan.FromDays(10)), Times.Once);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsAnonymous_WhenTokenNull()
    {
        // Act
        var result = await _authService.GetCurrentUserAsync(null);

        // Assert
        Assert.NotNull(result.Value);
        Assert.True(result.Value.IsAnonymous);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsAnonymous_WhenTokenCannotBeRead()
    {
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("token"))
            .Returns(Result<TokenModel>.Failure(new Error("Invalid token")));

        var result = await _authService.GetCurrentUserAsync("token");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsAnonymous);
        _repoMock.Verify(x => x.Get<AppUserRole>(), Times.Never);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    public async Task GetCurrentUserAsync_ReturnsAnonymous_WhenTokenIsExpired(int secondsUntilExpiry)
    {
        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("token"))
            .Returns(Result<TokenModel>.Success(new TokenModel
            {
                UserId = Guid.NewGuid(),
                Type = TokenTypes.Access,
                ExpiredAt = Now.AddSeconds(secondsUntilExpiry)
            }));

        var result = await _authService.GetCurrentUserAsync("token");

        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsAnonymous);
        _repoMock.Verify(x => x.Get<AppUserRole>(), Times.Never);
    }

    [Fact]
    public async Task GetCurrentUserAsync_ReturnsUser_WhenTokenValid()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var tokenData = new TokenModel
        {
            UserId = userId,
            Type = TokenTypes.Access,
            Login = "test",
            ContextType = "conference",
            ContextId = Guid.NewGuid(),
            ExpiredAt = Now.AddHours(1)
        };

        _tokenServiceMock.Setup(x => x.GetTokenRepresentation("token")).Returns(Result<TokenModel>.Success(tokenData));

        var userRoles = new List<AppUserRole>
        {
            new() { AppUserId = userId, UserRoleId = Roles.UserRoleId },
            new() { AppUserId = Guid.NewGuid(), UserRoleId = Roles.AdminRoleId }
        }.BuildMockDbSet();
        _repoMock.Setup(x => x.Get<AppUserRole>()).Returns(userRoles.Object);

        // Act
        var result = await _authService.GetCurrentUserAsync("token");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.False(result.Value.IsAnonymous);
        Assert.Equal(userId, result.Value.UserId);
        Assert.Equal(tokenData.Login, result.Value.UserName);
        Assert.Equal(tokenData.ContextType, result.Value.ContextType);
        Assert.Equal(tokenData.ContextId, result.Value.ContextId);
        Assert.Equal(Roles.UserRoleId, Assert.Single(result.Value.Roles));
    }
}
