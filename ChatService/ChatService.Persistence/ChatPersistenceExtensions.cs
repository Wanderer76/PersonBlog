using ChatService.Domain.Entities;
using Infrastructure.Extensions;
using Infrastructure.Interface;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.Persistence;

public static class ChatPersistenceExtensions
{
    public static void AddChatPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration["ConnectionStrings:ChatDbContext"]!;
        services.AddNpgSqlDbContext<ChatDbContext>(connectionString);
        services.AddScoped<IDbInitializer, ChatDbInitializer>();
        services.AddDefaultRepository<ChatDbContext, IChatEntity>();
    }
}
