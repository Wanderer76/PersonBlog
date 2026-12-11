using Authentication.Domain.Entities;
using Authentication.Service;
using Authentication.Service.Models;
using Authentication.Service.Models.Options;
using Authentication.Service.Service;
using AuthenticationApplication.Controllers;
using Infrastructure.Extensions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MockQueryable.Moq;
using Moq;
using Shared;
using Shared.Models;
using Shared.Persistence;
using Shared.Services;

namespace AuthTests;

public sealed class JwtAuthenticationTests : IDisposable
{
    private readonly Mock<IReadWriteRepository<IAuthEntity>> _repository = new();
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;
    private readonly AuthController _controller;
    private readonly IJwtTokenService _jwtService;

    public JwtAuthenticationTests()
    {
        var services = new ServiceCollection();
        services.AddSingleton(_repository.Object);
        services.AddSingleton(Mock.Of<ICurrentUserService>());
        services.AddSingleton(Mock.Of<ICacheService>());
        services.AddCustomJwtAuthentication();
        services.AddAuthServices(new TokenOptions(15, 60));

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
        var provider = _scope.ServiceProvider;
        _jwtService = provider.GetRequiredService<IJwtTokenService>();
        _controller = new AuthController(
            NullLogger<AuthController>.Instance,
            provider.GetRequiredService<IAuthService>(),
            provider.GetRequiredService<IUserContextService>())
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refresh_RejectsJwtWithInvalidSignatureOrExpiredLifetime(bool expired)
    {
        var expiry = DateTimeOffset.UtcNow.AddMinutes(expired ? -5 : 5);
        var (_, refresh) = IssueTokens(Guid.NewGuid(), expiry);
        var result = await _controller.Refresh(new RefreshTokenRequest
        {
            RefreshToken = expired ? refresh : CorruptSignature(refresh)
        });

        Assert.True(result.IsFailure);
        Assert.Empty(_repository.Invocations);
    }

    [Fact]
    public async Task Refresh_RotatesSignedToken_AndIssuesJwtWithPersistedId()
    {
        var userId = Guid.NewGuid();
        var expiry = DateTimeOffset.UtcNow.AddMinutes(5);
        var (_, refresh) = IssueTokens(userId, expiry);
        var previousToken = new Token
        {
            Id = _jwtService.GetTokenModel(refresh).Value.Id,
            AppUserId = userId,
            TokenType = TokenTypes.Refresh,
            ExpiredAt = expiry
        };
        var user = new AppUser
        {
            Id = userId,
            Login = "test",
            AppUserRoles = [new AppUserRole { AppUserId = userId, UserRoleId = Guid.NewGuid() }]
        };
        _repository.Setup(x => x.Get<AppUser>()).Returns(new List<AppUser> { user }.BuildMockDbSet().Object);
        _repository.Setup(x => x.Get<Token>()).Returns(new List<Token> { previousToken }.BuildMockDbSet().Object);
        _repository.Setup(x => x.Get<AppProfile>()).Returns(new List<AppProfile>().BuildMockDbSet().Object);
        var newTokens = new List<Token>();
        _repository.Setup(x => x.Add(It.IsAny<Token>())).Callback<IAuthEntity>(entity => newTokens.Add((Token)entity));

        var result = await _controller.Refresh(new RefreshTokenRequest { RefreshToken = refresh });

        Assert.True(result.IsSuccess);
        var newRefresh = _jwtService.GetTokenModel(result.Value.RefreshToken);
        Assert.True(newRefresh.IsSuccess);
        Assert.Equal(userId, newRefresh.Value.UserId);
        Assert.NotEqual(previousToken.Id, newRefresh.Value.Id);
        Assert.Equal(Assert.Single(newTokens, token => token.TokenType == TokenTypes.Refresh).Id, newRefresh.Value.Id);
        _repository.Verify(x => x.Remove(previousToken), Times.Once);
        _repository.Verify(x => x.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task Me_AcceptsSignedAccessToken_AndRejectsInvalidSignatureAndRefreshToken()
    {
        var userId = Guid.NewGuid();
        var (access, refresh) = IssueTokens(userId, DateTimeOffset.UtcNow.AddMinutes(5));
        _repository.Setup(x => x.Get<AppUserRole>()).Returns(new List<AppUserRole>().BuildMockDbSet().Object);

        Assert.Equal(userId, (await GetCurrentUser($"Bearer {access}")).UserId);
        Assert.True((await GetCurrentUser($"Bearer {CorruptSignature(access)}")).IsAnonymous);
        Assert.True((await GetCurrentUser($"Bearer {refresh}")).IsAnonymous);
        Assert.True((await GetCurrentUser("x")).IsAnonymous);
        _repository.Verify(x => x.Get<AppUserRole>(), Times.Once);
    }

    private (string Access, string Refresh) IssueTokens(Guid userId, DateTimeOffset expiry) =>
        _jwtService.GetJwtTokens(
            new TokenModel { Id = Guid.NewGuid(), UserId = userId, Login = "test", Type = TokenTypes.Access, ExpiredAt = expiry },
            new TokenModel { Id = Guid.NewGuid(), UserId = userId, Login = "test", Type = TokenTypes.Refresh, ExpiredAt = expiry });

    private async Task<UserModel> GetCurrentUser(string authorization)
    {
        _controller.Request.Headers.Authorization = authorization;
        var response = await _controller.GetCurrentUser();
        var body = Assert.IsType<OkObjectResult>(response.Result);
        return Assert.IsType<Result<UserModel>>(body.Value).Value;
    }

    private static string CorruptSignature(string token)
    {
        var signatureStart = token.LastIndexOf('.') + 1;
        var replacement = token[signatureStart] == 'A' ? 'B' : 'A';
        return token[..signatureStart] + replacement + token[(signatureStart + 1)..];
    }

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
