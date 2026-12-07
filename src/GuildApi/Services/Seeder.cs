using GuildApi.Data;
using GuildApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Services;

public static class Seeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Players.AnyAsync()) return;

        var now = DateTime.UtcNow;
        var hash = PasswordHasher.Hash("Abc@123");

        var admin = new Player { Username = "admin01", DisplayName = "Quản trị viên", PasswordHash = hash, Gold = 1000, Role = Roles.Admin };
        var players = Enumerable.Range(1, 10)
            .Select(i => new Player { Username = $"player{i:00}", DisplayName = $"Người chơi {i:00}", PasswordHash = hash, Gold = 1000, Role = Roles.Player })
            .ToList();
        db.Players.Add(admin);
        db.Players.AddRange(players);
        await db.SaveChangesAsync();

        var guildA = new Guild { GuildName = "Bang Rồng", MaxMembers = 10, Treasury = 0, CreatedAt = now };
        var guildB = new Guild { GuildName = "Bang Sóng", MaxMembers = 10, Treasury = 0, CreatedAt = now };
        db.Guilds.AddRange(guildA, guildB);
        await db.SaveChangesAsync();

        db.GuildMembers.AddRange(
            Member(players[0], guildA, Ranks.Leader, now),
            Member(players[1], guildA, Ranks.Officer, now),
            Member(players[2], guildA, Ranks.Member, now),
            Member(players[4], guildB, Ranks.Leader, now),
            Member(players[5], guildB, Ranks.Officer, now),
            Member(players[7], guildB, Ranks.Member, now),
            Member(players[8], guildA, Ranks.Member, now));
        players[0].Gold = 1000;
        players[4].Gold = 1000;

        db.JoinRequests.AddRange(
            Request(players[6], guildA, RequestStatuses.Pending, now),
            Request(players[8], guildA, RequestStatuses.Accepted, now.AddMinutes(-5)),
            Request(players[9], guildB, RequestStatuses.Rejected, now.AddMinutes(-3)));

        await db.SaveChangesAsync();
    }

    private static GuildMember Member(Player player, Guild guild, string rank, DateTime at) =>
        new() { PlayerId = player.PlayerId, GuildId = guild.GuildId, Rank = rank, ContributedGold = 0, JoinedAt = at };

    private static JoinRequest Request(Player player, Guild guild, string status, DateTime at) =>
        new() { PlayerId = player.PlayerId, GuildId = guild.GuildId, Status = status, CreatedAt = at, HandledAt = status == RequestStatuses.Pending ? null : at };
}
