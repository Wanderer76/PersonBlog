using ChatService.Application.Interfaces;
using ChatService.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace ChatService.Application;

public static class ApplicationDiExtensions
{
    public static void AddChatServiceApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<DefaultChatService>();
        services.AddScoped<MessageService>();
        services.AddScoped<IHasCurrentUserChat, HasCurrentUserChat>();
        services.AddScoped<IChatFileStorage, ChatFileStorage>();
    }
}
