using Authentication.Service.Models.Options;
using Authentication.Service.Service;
using Authentication.Service.Service.Implementation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shared.Services;

namespace Authentication.Service;

public static class AuthServiceExtensions
{
    public static void AddAuthServices(this IServiceCollection services,TokenOptions tokenOptions)
    {
        services.TryAddSingleton<IDateTimeManager, DateTimeService>();
        services.TryAddSingleton<IGuidManager, GuidService>();
        services.AddSingleton<TokenOptions>(x => tokenOptions);
        services.AddScoped<IAuthService, DefaultAuthService>();
        services.AddScoped<IUserContextService, DefaultUserContextService>();
        services.AddScoped<IOAuthService, DefaultOAuthService>();
        services.AddScoped<ITokenService, DefaultTokenService>();
    }
}
