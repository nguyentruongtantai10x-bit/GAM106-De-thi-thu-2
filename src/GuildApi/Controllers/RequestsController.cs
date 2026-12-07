using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/requests")]
[Authorize(Policy = "Player")]
public class RequestsController : ControllerBase
{
    private readonly AppDbContext _db;

    public RequestsController(AppDbContext db) => _db = db;

    [HttpPost("guilds/{guildId:int}")]
    public async Task<IActionResult> Send(int guildId)
    {
        var playerId = TokenService.CurrentPlayerId(User);
        if (TokenService.CurrentRole(User) == Roles.Admin)
            throw new AppException(403, "Admin không được tham gia bang hội");
        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == playerId))
            throw new AppException(409, "Bạn đã thuộc bang hội, không thể gửi đơn");
        if (await _db.JoinRequests.AnyAsync(r => r.PlayerId == playerId && r.Status == RequestStatuses.Pending))
            throw new AppException(409, "Bạn đang có đơn Pending khác");
        var guild = await _db.Guilds.FindAsync(guildId) ?? throw new AppException(404, "Không tìm thấy bang");
        var count = await _db.GuildMembers.CountAsync(m => m.GuildId == guildId);
        if (count >= guild.MaxMembers) throw new AppException(409, "Bang đã đủ thành viên");

        _db.JoinRequests.Add(new JoinRequest
        {
            PlayerId = playerId, GuildId = guildId, Status = RequestStatuses.Pending, CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã gửi đơn xin gia nhập"));
    }

    [HttpGet("me")]
    public async Task<IActionResult> Mine()
    {
        var items = await RequestQueries.ListAsync(_db, r => r.PlayerId == TokenService.CurrentPlayerId(User));
        return Ok(items);
    }

    [HttpDelete("{requestId:int}")]
    public async Task<IActionResult> Cancel(int requestId)
    {
        var request = await _db.JoinRequests.FindAsync(requestId) ?? throw new AppException(404, "Không tìm thấy đơn");
        if (request.PlayerId != TokenService.CurrentPlayerId(User))
            throw new AppException(403, "Bạn không có quyền hủy đơn này");
        if (request.Status != RequestStatuses.Pending)
            throw new AppException(409, "Chỉ được hủy đơn đang Pending");
        request.Status = RequestStatuses.Cancelled;
        request.HandledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã hủy đơn"));
    }

    [HttpPost("{requestId:int}/accept")]
    [Authorize(Policy = "Officer")]
    public async Task<IActionResult> Accept(int requestId)
    {
        var myMember = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User))
            ?? throw new AppException(403, "Bạn không có quyền duyệt đơn");
        var request = await _db.JoinRequests.FindAsync(requestId) ?? throw new AppException(404, "Không tìm thấy đơn");
        if (request.GuildId != myMember.GuildId) throw new AppException(403, "Đơn không thuộc bang của bạn");
        if (request.Status != RequestStatuses.Pending) throw new AppException(409, "Đơn không còn ở trạng thái Pending");

        await using var tx = await _db.Database.BeginTransactionAsync();
        request = (await _db.JoinRequests.FindAsync(requestId))!;
        var guild = (await _db.Guilds.FindAsync(request.GuildId))!;
        var count = await _db.GuildMembers.CountAsync(m => m.GuildId == guild.GuildId);
        if (count >= guild.MaxMembers) throw new AppException(409, "Bang đã đủ thành viên");
        if (await _db.GuildMembers.AnyAsync(m => m.PlayerId == request.PlayerId))
            throw new AppException(409, "Người chơi đã thuộc bang khác");

        request.Status = RequestStatuses.Accepted;
        request.HandledAt = DateTime.UtcNow;
        _db.GuildMembers.Add(new GuildMember
        {
            PlayerId = request.PlayerId, GuildId = guild.GuildId, Rank = Ranks.Member, ContributedGold = 0, JoinedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return Ok(new OkDto("Đã duyệt đơn"));
    }

    [HttpPost("{requestId:int}/reject")]
    [Authorize(Policy = "Officer")]
    public async Task<IActionResult> Reject(int requestId)
    {
        var myMember = await _db.GuildMembers.FindAsync(TokenService.CurrentPlayerId(User))
            ?? throw new AppException(403, "Bạn không có quyền từ chối đơn");
        var request = await _db.JoinRequests.FindAsync(requestId) ?? throw new AppException(404, "Không tìm thấy đơn");
        if (request.GuildId != myMember.GuildId) throw new AppException(403, "Đơn không thuộc bang của bạn");
        if (request.Status != RequestStatuses.Pending) throw new AppException(409, "Đơn không còn ở trạng thái Pending");
        request.Status = RequestStatuses.Rejected;
        request.HandledAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đã từ chối đơn"));
    }
}
