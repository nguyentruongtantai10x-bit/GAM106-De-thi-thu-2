using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GuildApi.Models;
using Microsoft.IdentityModel.Tokens;

namespace GuildApi.Services;

public class AppException : Exception
{
    public int Status { get; }
    public AppException(int status, string message) : base(message) => Status = status;
}

public static class PasswordHasher
{
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, 32);
        return Convert.ToHexString(salt) + "$" + Convert.ToHexString(hash);
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 2) return false;
        var salt = Convert.FromHexString(parts[0]);
        var expected = Convert.FromHexString(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

public sealed class TokenRevocation
{
    private readonly ConcurrentDictionary<string, byte> _revoked = new();

    public void Revoke(string? jti)
    {
        if (!string.IsNullOrEmpty(jti)) _revoked.TryAdd(jti, 0);
    }

    public bool IsRevoked(string? jti) => !string.IsNullOrEmpty(jti) && _revoked.ContainsKey(jti);
}

public class TokenService
{
    private readonly IConfiguration _config;
    private readonly TokenRevocation _revocation;

    public TokenService(IConfiguration config, TokenRevocation revocation)
    {
        _config = config;
        _revocation = revocation;
    }

    public string Create(Player player)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var jti = Guid.NewGuid().ToString("N");
        var pwdVersion = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(player.PasswordHash)))[..16];
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, player.PlayerId.ToString()),
            new Claim(ClaimTypes.Name, player.Username),
            new Claim(ClaimTypes.Role, player.Role),
            new Claim(JwtRegisteredClaimNames.Jti, jti),
            new Claim("pwdv", pwdVersion)
        };
        var token = new JwtSecurityToken(
            issuer: "GuildApi",
            audience: "GuildApi",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void RevokeCurrent(ClaimsPrincipal user) =>
        _revocation.Revoke(user.FindFirstValue(JwtRegisteredClaimNames.Jti));

    public static string PasswordVersion(ClaimsPrincipal user) =>
        user.FindFirstValue("pwdv") ?? string.Empty;

    public static int CurrentPlayerId(ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static string CurrentRole(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Role) ?? Roles.Player;
}
