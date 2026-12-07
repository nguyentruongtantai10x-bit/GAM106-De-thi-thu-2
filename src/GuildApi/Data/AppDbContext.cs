using GuildApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Player> Players => Set<Player>();
    public DbSet<Guild> Guilds => Set<Guild>();
    public DbSet<GuildMember> GuildMembers => Set<GuildMember>();
    public DbSet<JoinRequest> JoinRequests => Set<JoinRequest>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Player>(e =>
        {
            e.HasIndex(p => p.Username).IsUnique();
            e.Property(p => p.Gold).HasDefaultValue(0);
        });

        model.Entity<Guild>(e =>
        {
            e.HasIndex(g => g.GuildName).IsUnique();
        });

        model.Entity<GuildMember>(e =>
        {
            e.HasOne(m => m.Player).WithOne(p => p.GuildMember)
                .HasForeignKey<GuildMember>(m => m.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(m => m.Guild).WithMany(g => g.Members)
                .HasForeignKey(m => m.GuildId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<JoinRequest>(e =>
        {
            e.HasOne(r => r.Player).WithMany()
                .HasForeignKey(r => r.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Guild).WithMany(g => g.Requests)
                .HasForeignKey(r => r.GuildId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(r => new { r.PlayerId, r.Status });
            e.HasIndex(r => new { r.GuildId, r.Status });
        });
    }
}
