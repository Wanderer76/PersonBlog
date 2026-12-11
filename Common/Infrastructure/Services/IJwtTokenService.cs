using Microsoft.IdentityModel.Tokens;
using Shared;
using Shared.Utils;
using Shared.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Infrastructure.Services;
public interface IJwtTokenService
{
    (string Access, string Refresh) GetJwtTokens(TokenModel access, TokenModel refresh);
    Result<TokenModel> GetTokenModel(string token);
}

internal sealed class DefauleJWtTokenService : IJwtTokenService
{
    private static readonly TokenValidationParameters ValidationParameters = new()
    {
        RequireSignedTokens = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = AuthOptions.GetSymmetricSecurityKey(),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = true,
        ValidIssuer = AuthOptions.ISSUER,
        ValidateAudience = true,
        ValidAudience = AuthOptions.AUDIENCE,
        RequireExpirationTime = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };

    public (string Access, string Refresh) GetJwtTokens(TokenModel access, TokenModel refresh)
    {
        var accessClaims = new List<Claim>
        {
            new(AppClaimTypes.Id, access.Id.ToString()),
            new(AppClaimTypes.RoleId, access.RoleId.ToString()),
            new(AppClaimTypes.Login,access.Login),
            new(AppClaimTypes.UserId,access.UserId.ToString()),
            new(AppClaimTypes.Type,access.Type),
            new(ContextClaimTypes.Type, access.ContextType ?? string.Empty),
            new(ContextClaimTypes.Id, access.ContextId.ToString()),
            new(AppClaimTypes.BlogId,
                (access.ContextType == UserContextTypes.Blog ? access.ContextId : Guid.Empty).ToString()),
            new(AppClaimTypes.ExpiredAt,access.ExpiredAt.ToString()),
        };

        var refreshClaims = new List<Claim>
        {
            new(AppClaimTypes.Id, refresh.Id.ToString()),
            new(AppClaimTypes.RoleId, refresh.RoleId.ToString()),
            new(AppClaimTypes.Login,refresh.Login),
            new(AppClaimTypes.UserId,refresh.UserId.ToString()),
            new(AppClaimTypes.Type,refresh.Type),
            new(ContextClaimTypes.Type, refresh.ContextType ?? string.Empty),
            new(ContextClaimTypes.Id, refresh.ContextId.ToString()),
            new(AppClaimTypes.BlogId,
                (refresh.ContextType == UserContextTypes.Blog ? refresh.ContextId : Guid.Empty).ToString()),
            new(AppClaimTypes.ExpiredAt,refresh.ExpiredAt.ToString()),
        };

        var jwt = new JwtSecurityToken(
                claims: accessClaims,
                issuer: AuthOptions.ISSUER,
                audience: AuthOptions.AUDIENCE,
                expires: access.ExpiredAt.UtcDateTime,
                signingCredentials: new SigningCredentials(AuthOptions.GetSymmetricSecurityKey(), SecurityAlgorithms.HmacSha256));

        var refreshJwt = new JwtSecurityToken(
                claims: refreshClaims,
                issuer: AuthOptions.ISSUER,
                audience: AuthOptions.AUDIENCE,
                expires: refresh.ExpiredAt.UtcDateTime,
                signingCredentials: new SigningCredentials(AuthOptions.GetSymmetricSecurityKey(), SecurityAlgorithms.HmacSha256));

        var encodedJwt = new JwtSecurityTokenHandler().WriteToken(jwt);
        var encodedRefreshJwt = new JwtSecurityTokenHandler().WriteToken(refreshJwt);

        return (encodedJwt, encodedRefreshJwt);
    }
    public Result<TokenModel> GetTokenModel(string token)
    {
        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(token))
            return new Error("cannot read token");

        JwtSecurityToken jwtToken;
        try
        {
            handler.ValidateToken(token, ValidationParameters, out var validatedToken);
            jwtToken = (JwtSecurityToken)validatedToken;
        }
        catch (Exception ex) when (ex is SecurityTokenException or ArgumentException)
        {
            return new Error("invalid token");
        }

        var login = jwtToken.Payload.GetValueOrDefault(AppClaimTypes.Login) as string;
        var type = jwtToken.Payload.GetValueOrDefault(AppClaimTypes.Type) as string;
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(type) ||
            !Guid.TryParse(jwtToken.Payload.GetValueOrDefault(AppClaimTypes.Id) as string, out var id) ||
            !Guid.TryParse(jwtToken.Payload.GetValueOrDefault(AppClaimTypes.RoleId) as string, out var roleId) ||
            !Guid.TryParse(jwtToken.Payload.GetValueOrDefault(AppClaimTypes.UserId) as string, out var userId))
        {
            return new Error("invalid token");
        }

        var contextType = jwtToken.Payload.GetValueOrDefault(ContextClaimTypes.Type) as string;
        if (!Guid.TryParse(jwtToken.Payload.GetValueOrDefault(ContextClaimTypes.Id) as string, out var contextId))
            Guid.TryParse(jwtToken.Payload.GetValueOrDefault(AppClaimTypes.BlogId) as string, out contextId);

        if (string.IsNullOrWhiteSpace(contextType) && contextId != Guid.Empty)
            contextType = UserContextTypes.Blog;

        return new TokenModel
        {
            Id = id,
            RoleId = roleId,
            UserId = userId,
            Type = type,
            ExpiredAt = jwtToken.ValidTo,
            Login = login,
            ContextType = contextType,
            ContextId = contextId
        };
    }
}
