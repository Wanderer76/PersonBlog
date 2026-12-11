using Authentication.Contract;
using ChatService.Application;
using ChatService.Persistence;
using Infrastructure.Extensions;
using Infrastructure.Interface;
using Infrastructure.Middleware;
using FileStorage.Service;
using Profile.Contract;
using Shared.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Host.AddSerilogLogger(builder.Configuration);
builder.Services.AddEndpointsApiExplorer();
builder.AddServiceDefaults();

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddChatServiceApplicationServices();
builder.Services.AddChatPersistence(builder.Configuration);
builder.Services.AddUserSessionServices(s => { s.BaseUrl = builder.Configuration["AppUrls:Auth"]!; });
builder.Services.AddCustomJwtAuthentication();
builder.Services.AddFileStorage(builder.Configuration.GetSection("FileStorageOptions").Get<FileStorageOptions>()!);
builder.Services.AddProfileHttpClient(builder.Configuration);
builder.Services.AddSingleton<IGuidManager, GuidService>();
builder.Services.AddSingleton<IDateTimeManager, DateTimeService>();

var app = builder.Build();

app.MapDefaultEndpoints();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{

    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    var initializers = scope.ServiceProvider.GetServices<IDbInitializer>();
    foreach (var initializer in initializers)
    {
        initializer.Initialize();
    }
}


app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(policy => policy.WithOrigins("*").AllowAnyHeader().AllowAnyMethod());
app.UseAuthentication();
app.UseJwtMiddleware();
app.UseAuthorization();
app.MapControllers();
app.MapDefaultEndpoints();

app.Run();
