using System.Text.RegularExpressions;
using GuildApi.Data;
using GuildApi.Dtos;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GuildApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokens;

    public AuthController(AppDbContext db, TokenService tokens)
    {
        _db = db;
        _tokens = tokens;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest req)
    {
        var username = req.Username?.Trim() ?? string.Empty;
        if (!Regex.IsMatch(username, @"^[A-Za-z0-9]{4,20}$"))
            throw new AppException(400, "Username phải có từ 4 đến 20 ký tự, chỉ gồm chữ cái không dấu và chữ số");
        if (string.IsNullOrWhiteSpace(req.Password) || req.Password.Length < 6)
            throw new AppException(400, "Mật khẩu phải có tối thiểu 6 ký tự");
        if (string.IsNullOrWhiteSpace(req.DisplayName))
            throw new AppException(400, "DisplayName là bắt buộc");
        if (await _db.Players.AnyAsync(p => p.Username.ToLower() == username.ToLower()))
            throw new AppException(409, "Username đã tồn tại");

        var player = new Player
        {
            Username = username,
            DisplayName = req.DisplayName.Trim(),
            PasswordHash = PasswordHasher.Hash(req.Password),
            Gold = 1000,
            Role = Roles.Player
        };
        _db.Players.Add(player);
        await _db.SaveChangesAsync();
        return Ok(new OkDto("Đăng ký thành công"));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        var player = await _db.Players.FirstOrDefaultAsync(p => p.Username.ToLower() == req.Username.Trim().ToLower());
        if (player is null || !PasswordHasher.Verify(req.Password ?? string.Empty, player.PasswordHash))
            throw new AppException(401, "Sai tài khoản hoặc mật khẩu");
        if (player.IsLocked) throw new AppException(401, "Tài khoản đã bị khóa");

        WriteCookie(_tokens.Create(player));
        return Ok(new LoginResponse
        {
            PlayerId = player.PlayerId,
            Username = player.Username,
            DisplayName = player.DisplayName,
            Role = player.Role,
            Gold = player.Gold
        });
    }

    [HttpGet("me")]
    [Authorize(Policy = "Player")]
    public async Task<IActionResult> Me()
    {
        var dto = await PlayerQueries.ToDtoAsync(_db, TokenService.CurrentPlayerId(User));
        return Ok(dto);
    }

    [HttpPost("change-password")]
    [Authorize(Policy = "Player")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
    {
        var player = await _db.Players.FindAsync(TokenService.CurrentPlayerId(User));
        if (player is null) throw new AppException(401, "Không xác thực được người dùng");
        if (!PasswordHasher.Verify(req.CurrentPassword, player.PasswordHash))
            throw new AppException(400, "Mật khẩu hiện tại không đúng");
        if (req.NewPassword == req.CurrentPassword || req.NewPassword.Length < 6)
            throw new AppException(400, "Mật khẩu mới phải khác mật khẩu cũ và có tối thiểu 6 ký tự");

        player.PasswordHash = PasswordHasher.Hash(req.NewPassword);
        await _db.SaveChangesAsync();
        _tokens.RevokeCurrent(User);
        Response.Cookies.Delete("guild_token");
        return Ok(new OkDto("Đổi mật khẩu thành công, vui lòng đăng nhập lại"));
    }

    [HttpPost("logout")]
    [Authorize(Policy = "Player")]
    public IActionResult Logout()
    {
        _tokens.RevokeCurrent(User);
        Response.Cookies.Delete("guild_token");
        return Ok(new OkDto("Đăng xuất thành công"));
    }

    private void WriteCookie(string token)
    {
        Response.Cookies.Append("guild_token", token, new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Secure = false,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddHours(2)
        });
    }
}
