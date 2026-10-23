using Infrastructure.Middleware;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Profile.Contract.HttpClients;

namespace Profile.Contract;

public static class ProfileContractExtensions
{
    public static void AddProfileHttpClient(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient("Profile", x =>
        {
            x.BaseAddress = new Uri(configuration["AppUrls:Profile"]);
        }).AddHttpMessageHandler<HeaderClientHandler>();

        services.AddHttpClient<ProfileHttpClient>(x =>
        {
            x.BaseAddress = new Uri(configuration["AppUrls:Profile"]);
        }).AddHttpMessageHandler<HeaderClientHandler>();

        services.AddTransient<IProfileContractService>(provider => provider.GetRequiredService<ProfileHttpClient>());
    }
}
