using System.Security.Cryptography;
using System.Text;
using GuildApi.Data;
using GuildApi.Models;
using GuildApi.Services;
using Microsoft.AspNetCore.Authorization;

namespace GuildApi.Auth;

public sealed class PlayerStatusRequirement : IAuthorizationRequirement { }

public sealed class RoleRequirement : IAuthorizationRequirement
{
    public string Role { get; }
    public RoleRequirement(string role) => Role = role;
}

public sealed class GuildRankRequirement : IAuthorizationRequirement
{
    public string[] Ranks { get; }
    public GuildRankRequirement(params string[] ranks) => Ranks = ranks;
}

public sealed class PlayerStatusHandler : AuthorizationHandler<PlayerStatusRequirement>
{
    private readonly AppDbContext _db;
    private readonly TokenRevocation _revocation;

    public PlayerStatusHandler(AppDbContext db, TokenRevocation revocation)
    {
        _db = db;
        _revocation = revocation;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PlayerStatusRequirement requirement)
    {
        var id = TokenService.CurrentPlayerId(context.User);
        var jti = context.User.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
        if (_revocation.IsRevoked(jti)) throw new AppException(401, "Phiên đăng nhập đã hết hiệu lực");

        var player = await _db.Players.FindAsync(id);
        if (player is null) throw new AppException(401, "Không xác thực được người dùng");
        if (player.IsLocked) throw new AppException(401, "Tài khoản đã bị khóa");

        var version = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(player.PasswordHash)))[..16];
        if (version != TokenService.PasswordVersion(context.User))
            throw new AppException(401, "Mật khẩu đã thay đổi, vui lòng đăng nhập lại");

        if (TokenService.CurrentRole(context.User) != player.Role)
        {
            context.Fail(new AuthorizationFailureReason(this, "Vai trò đã thay đổi"));
            return;
        }

        context.Succeed(requirement);
    }
}

public sealed class RoleHandler : AuthorizationHandler<RoleRequirement>
{
    private readonly AppDbContext _db;

    public RoleHandler(AppDbContext db) => _db = db;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, RoleRequirement requirement)
    {
        var id = TokenService.CurrentPlayerId(context.User);
        var player = await _db.Players.FindAsync(id);
        if (player is not null && player.Role == requirement.Role) context.Succeed(requirement);
    }
}

public sealed class GuildRankHandler : AuthorizationHandler<GuildRankRequirement>
{
    private readonly AppDbContext _db;

    public GuildRankHandler(AppDbContext db) => _db = db;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, GuildRankRequirement requirement)
    {
        var id = TokenService.CurrentPlayerId(context.User);
        var member = await _db.GuildMembers.FindAsync(id);
        if (member is not null && requirement.Ranks.Contains(member.Rank)) context.Succeed(requirement);
    }
}
