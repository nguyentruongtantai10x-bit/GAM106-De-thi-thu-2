using GuildApi.Data;
using GuildApi.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Services;

public static class PlayerQueries
{
    public static Task<PlayerDto?> ToDtoAsync(AppDbContext db, int playerId) =>
        db.Players.AsNoTracking()
            .Where(p => p.PlayerId == playerId)
            .Select(p => new PlayerDto
            {
                PlayerId = p.PlayerId,
                Username = p.Username,
                DisplayName = p.DisplayName,
                Gold = p.Gold,
                Role = p.Role,
                GuildName = p.GuildMember != null ? p.GuildMember.Guild.GuildName : null,
                Rank = p.GuildMember != null ? p.GuildMember.Rank : null,
                ContributedGold = p.GuildMember != null ? p.GuildMember.ContributedGold : null
            }).FirstOrDefaultAsync();
}
