using GuildApi.Auth;
using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/guilds")]
[Authorize(Policy = "Player")]
public class GuildsController : ControllerBase
{
    private readonly AppDbContext _db;

    public GuildsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 20);
        var query = _db.Guilds.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(g => g.GuildName.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(g => g.GuildId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(g => new GuildListItemDto
            {
                GuildId = g.GuildId,
                GuildName = g.GuildName,
                LeaderName = g.Members.Where(m => m.Rank == Ranks.Leader).Select(m => m.Player.DisplayName).FirstOrDefault() ?? string.Empty,
                MemberCount = g.Members.Count(),
                MaxMembers = g.MaxMembers,
                Treasury = g.Treasury
            }).ToListAsync();

        return Ok(new PagedResult<GuildListItemDto>
        {
            Items = items,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGuildRequest req)
    {
        var playerId = TokenService.CurrentPlayerId(User);
        if (TokenService.CurrentRole(User) == Roles.Admin)
            throw new AppException(403, "Admin không được tham gia bang hội");
        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == playerId))
            throw new AppException(409, "Bạn đã thuộc bang hội khác");
        if (string.IsNullOrWhiteSpace(req.GuildName))
            throw new AppException(400, "Tên bang là bắt buộc");
        var name = req.GuildName.Trim();
        if (await _db.Guilds.AnyAsync(g => g.GuildName.ToLower() == name.ToLower()))
            throw new AppException(409, "Tên bang đã tồn tại");

        await using var tx = await _db.Database.BeginTransactionAsync();
        var player = await _db.Players.FindAsync(playerId) ?? throw new AppException(401, "Không xác thực được người dùng");
        if (player.Gold < 500) throw new AppException(409, "Không đủ 500 Gold để tạo bang");

        var guild = new Guild { GuildName = name, MaxMembers = 10, Treasury = 0, CreatedAt = DateTime.UtcNow };
        _db.Guilds.Add(guild);
        await _db.SaveChangesAsync();
        player.Gold -= 500;
        _db.GuildMembers.Add(new GuildMember
        {
            PlayerId = playerId, GuildId = guild.GuildId, Rank = Ranks.Leader, ContributedGold = 0, JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new { guild.GuildId, guild.GuildName, guild.MaxMembers, guild.Treasury });
    }

    [HttpGet("{guildId:int}/members")]
    public async Task<IActionResult> Members(int guildId)
    {
        var myMember = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User));
        if (myMember is null || myMember.GuildId != guildId)
            throw new AppException(403, "Bạn không phải thành viên của bang này");

        var items = await _db.GuildMembers.AsNoTracking()
            .Where(m => m.GuildId == guildId)
            .OrderByDescending(m => m.Rank == Ranks.Leader)
            .ThenByDescending(m => m.Rank == Ranks.Officer)
            .ThenByDescending(m => m.ContributedGold)
            .Select(m => new MemberDto
            {
                PlayerId = m.PlayerId,
                Username = m.Player.Username,
                DisplayName = m.Player.DisplayName,
                Rank = m.Rank,
                ContributedGold = m.ContributedGold,
                JoinedAt = m.JoinedAt
            }).ToListAsync();
        return Ok(items);
    }

    [HttpPut("{guildId:int}")]
    [Authorize(Policy = "Leader")]
    public async Task<IActionResult> Update(int guildId, [FromBody] UpdateGuildRequest req)
    {
        var guild = await MyGuildAsync(guildId);
        if (req.GuildName is not null)
        {
            var name = req.GuildName.Trim();
            if (string.IsNullOrWhiteSpace(name)) throw new AppException(400, "Tên bang là bắt buộc");
            if (await _db.Guilds.AnyAsync(g => g.GuildId != guildId && g.GuildName.ToLower() == name.ToLower()))
                throw new AppException(409, "Tên bang đã tồn tại");
            guild.GuildName = name;
        }
        if (req.MaxMembers is not null)
        {
            if (req.MaxMembers < 10 || req.MaxMembers > 50)
                throw new AppException(400, "MaxMembers phải nằm trong khoảng 10 đến 50");
            var count = await _db.GuildMembers.CountAsync(m => m.GuildId == guildId);
            if (req.MaxMembers < count) throw new AppException(409, "MaxMembers không được nhỏ hơn số thành viên hiện tại");
            guild.MaxMembers = req.MaxMembers.Value;
        }
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Cập nhật bang thành công"));
    }

    [HttpDelete("{guildId:int}")]
    [Authorize(Policy = "Leader")]
    public async Task<IActionResult> Dissolve(int guildId)
    {
        var guild = await MyGuildAsync(guildId);
        var count = await _db.GuildMembers.CountAsync(m => m.GuildId == guildId);
        if (count != 1) throw new AppException(409, "Chỉ được giải tán khi bang còn duy nhất Leader");

        await using var tx = await _db.Database.BeginTransactionAsync();
        guild = await _db.Guilds.FindAsync(guildId) ?? throw new AppException(404, "Không tìm thấy bang");
        var leader = (await _db.Players.FindAsync(TokenService.CurrentPlayerId(User)))!;
        leader.Gold += guild.Treasury;
        var pending = await _db.JoinRequests.Where(r => r.GuildId == guildId && r.Status == RequestStatuses.Pending).ToListAsync();
        foreach (var request in pending)
        {
            request.Status = RequestStatuses.Rejected;
            request.HandledAt = DateTime.UtcNow;
        }
        _db.GuildMembers.RemoveRange(_db.GuildMembers.Where(m => m.GuildId == guildId));
        await _db.SaveChangesAsync();
        _db.Guilds.Remove(guild);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new OkDto("Giải tán bang thành công"));
    }

    [HttpGet("{guildId:int}/requests")]
    [Authorize(Policy = "Officer")]
    public async Task<IActionResult> PendingRequests(int guildId)
    {
        var myMember = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User));
        if (myMember is null || myMember.GuildId != guildId)
            throw new AppException(403, "Bạn không có quyền xem đơn của bang này");
        var items = await RequestQueries.ListAsync(_db, g => g.GuildId == guildId && g.Status == RequestStatuses.Pending);
        return Ok(items);
    }

    private async Task<Guild> MyGuildAsync(int guildId)
    {
        var member = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User));
        if (member is null || member.GuildId != guildId || member.Rank != Ranks.Leader)
            throw new AppException(403, "Chỉ Leader của bang được thực hiện chức năng này");
        return await _db.Guilds.FindAsync(guildId) ?? throw new AppException(404, "Không tìm thấy bang");
    }
}

public static class RequestQueries
{
    public static Task<List<JoinRequestDto>> ListAsync(AppDbContext db, System.Linq.Expressions.Expression<Func<JoinRequest, bool>> filter) =>
        db.JoinRequests.AsNoTracking().Where(filter)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new JoinRequestDto
            {
                RequestId = r.RequestId,
                PlayerId = r.PlayerId,
                Username = r.Player.Username,
                GuildId = r.GuildId,
                GuildName = r.Guild.GuildName,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                HandledAt = r.HandledAt
            }).ToListAsync();
}
