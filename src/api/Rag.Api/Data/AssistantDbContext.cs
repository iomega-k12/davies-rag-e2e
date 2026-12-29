using Microsoft.EntityFrameworkCore;

namespace Rag.Api.Data;

/// <summary>The users, their preferences and their chats. The scripts in scripts\database create the tables, not EF Core.</summary>
internal sealed class AssistantDbContext(DbContextOptions<AssistantDbContext> options) : DbContext(options)
{
    public DbSet<UserRow> Users => Set<UserRow>();
    public DbSet<PreferenceRow> Preferences => Set<PreferenceRow>();
    public DbSet<ChatRow> Chats => Set<ChatRow>();
    public DbSet<MessageRow> Messages => Set<MessageRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<UserRow>().HasKey(user => user.UserId);
        model.Entity<PreferenceRow>().HasKey(preferences => preferences.UserId);
        model.Entity<ChatRow>().HasKey(chat => chat.ChatId);
        model.Entity<ChatRow>().Property(chat => chat.ChatId).ValueGeneratedNever();
        model.Entity<ChatRow>().HasMany(chat => chat.Messages).WithOne().HasForeignKey(message => message.ChatId);
        model.Entity<MessageRow>().HasKey(message => message.MessageId);
    }
}
