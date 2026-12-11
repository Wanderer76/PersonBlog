using Infrastructure.Interface;
using Microsoft.EntityFrameworkCore;

namespace ChatService.Persistence;

internal class ChatDbInitializer : IDbInitializer
{
    private readonly ChatDbContext _context;

    public ChatDbInitializer(ChatDbContext context)
    {
        _context = context;
    }

    public void Initialize()
    {
        _context.Database.Migrate();
    }
}
