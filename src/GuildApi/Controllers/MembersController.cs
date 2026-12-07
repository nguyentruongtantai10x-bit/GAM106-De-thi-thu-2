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
[Route("api/members")]
[Authorize(Policy = "Player")]
public class MembersController : ControllerBase
{
    private readonly AppDbContext _db;

    public MembersController(AppDbContext db) => _db = db;

    [HttpPost("contribute")]
    [Authorize(Policy = "Member")]
    public async Task<IActionResult> Contribute([FromBody] ContributeRequest req)
    {
        if (req.Amount <= 0) throw new AppException(400, "Số vàng góp phải lớn hơn 0");
        var playerId = TokenService.CurrentPlayerId(User);
        await using var tx = await _db.Database.BeginTransactionAsync();
        var player = await _db.Players.FindAsync(playerId) ?? throw new AppException(401, "Không xác thực được người dùng");
        if (player.Gold < req.Amount) throw new AppException(409, "Không đủ Gold để góp");
        var member = await _db.GuildMembers.FindAsync(playerId) ?? throw new AppException(409, "Bạn chưa thuộc bang nào");
        var guild = await _db.Guilds.FindAsync(member.GuildId) ?? throw new AppException(404, "Không tìm thấy bang");
        player.Gold -= req.Amount;
        guild.Treasury += req.Amount;
        member.ContributedGold += req.Amount;
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new OkDto("Góp vàng thành công"));
    }

    [HttpPost("leave")]
    [Authorize(Policy = "Member")]
    public async Task<IActionResult> Leave()
    {
        var playerId = TokenService.CurrentPlayerId(User);
        var member = await _db.GuildMembers.FindAsync(playerId) ?? throw new AppException(409, "Bạn chưa thuộc bang nào");
        if (member.Rank == Ranks.Leader && await _db.GuildMembers.CountAsync(m => m.GuildId == member.GuildId) > 1)
            throw new AppException(409, "Leader không được rời bang khi còn thành viên khác");
        _db.GuildMembers.Remove(member);
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã rời bang"));
    }

    [HttpPost("{targetPlayerId:int}/kick")]
    [Authorize(Policy = "Officer")]
    public async Task<IActionResult> Kick(int targetPlayerId)
    {
        var actor = (await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User)))!;
        var target = await _db.GuildMembers.FindAsync(targetPlayerId);
        if (target is null || target.GuildId != actor.GuildId)
            throw new AppException(404, "Không tìm thấy thành viên trong bang");
        if (Ranks.Level(target.Rank) >= Ranks.Level(actor.Rank))
            throw new AppException(403, "Không được đuổi người có Rank bằng hoặc cao hơn mình");
        _db.GuildMembers.Remove(target);
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã đuổi thành viên"));
    }

    [HttpPost("{targetPlayerId:int}/promote")]
    [Authorize(Policy = "Leader")]
    public async Task<IActionResult> Promote(int targetPlayerId)
    {
        var actor = await MyLeaderAsync();
        var target = await TargetAsync(targetPlayerId, actor.GuildId);
        if (target.Rank != Ranks.Member) throw new AppException(409, "Chỉ được thăng chức Member lên Officer");
        if (await _db.GuildMembers.CountAsync(m => m.GuildId == actor.GuildId && m.Rank == Ranks.Officer) >= 3)
            throw new AppException(409, "Mỗi bang tối đa 3 Officer");
        target.Rank = Ranks.Officer;
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Thăng chức thành công"));
    }

    [HttpPost("{targetPlayerId:int}/demote")]
    [Authorize(Policy = "Leader")]
    public async Task<IActionResult> Demote(int targetPlayerId)
    {
        var actor = await MyLeaderAsync();
        var target = await TargetAsync(targetPlayerId, actor.GuildId);
        if (target.Rank != Ranks.Officer) throw new AppException(409, "Chỉ được giáng chức Officer xuống Member");
        target.Rank = Ranks.Member;
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Giáng chức thành công"));
    }

    [HttpPost("transfer-leader")]
    [Authorize(Policy = "Leader")]
    public async Task<IActionResult> TransferLeader([FromBody] TransferLeaderRequest req)
    {
        var actor = await MyLeaderAsync();
        var target = await TargetAsync(req.TargetPlayerId, actor.GuildId);
        actor.Rank = Ranks.Member;
        target.Rank = Ranks.Leader;
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã nhường chức Leader"));
    }

    private async Task<GuildMember> MyLeaderAsync()
    {
        var member = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User));
        if (member is null || member.Rank != Ranks.Leader)
            throw new AppException(403, "Chỉ Leader được thực hiện chức năng này");
        return member;
    }

    private async Task<GuildMember> TargetAsync(int targetPlayerId, int guildId)
    {
        var target = await _db.GuildMembers.FindAsync(targetPlayerId);
        if (target is null || target.GuildId != guildId)
            throw new AppException(404, "Không tìm thấy thành viên trong bang");
        return target;
    }
}
