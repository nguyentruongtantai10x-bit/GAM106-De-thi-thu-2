using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = "Admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;

    public AdminController(AppDbContext db) => _db = db;

    [HttpGet("players")]
    public async Task<IActionResult> Players([FromQuery] int page = 1, [FromQuery] int pageSize = 10, [FromQuery] string? search = null)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 20);
        var query = _db.Players.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Username.ToLower().Contains(term));
        }

        var total = await query.CountAsync();
        var items = await query.OrderBy(p => p.PlayerId)
            .Skip((page - 1) * pageSize).Take(pageSize)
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
            }).ToListAsync();

        return Ok(new PagedResult<PlayerDto>
        {
            Items = items, TotalItems = total, TotalPages = (int)Math.Ceiling(total / (double)pageSize),
            Page = page, PageSize = pageSize
        });
    }

    [HttpPut("players/{playerId:int}/lock")]
    public async Task<IActionResult> Lock(int playerId) => await SetLock(playerId, true);

    [HttpPut("players/{playerId:int}/unlock")]
    public async Task<IActionResult> Unlock(int playerId) => await SetLock(playerId, false);

    private async Task<IActionResult> SetLock(int playerId, bool locked)
    {
        var player = await _db.Players.FindAsync(playerId) ?? throw new AppException(404, "Không tìm thấy người chơi");
        if (player.Role == Roles.Admin) throw new AppException(403, "Không được khóa tài khoản Admin");
        player.IsLocked = locked;
        await _db.SaveChangesAsync();
        return Ok(new OkDto(locked ? "Đã khóa tài khoản" : "Đã mở khóa tài khoản"));
    }
}
