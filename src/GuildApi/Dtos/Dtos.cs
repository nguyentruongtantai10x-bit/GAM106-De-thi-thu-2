using System.ComponentModel.DataAnnotations;

namespace GuildApi.Dtos;

public class RegisterRequest
{
    [Required] public string Username { get; set; } = null!;
    [Required] public string Password { get; set; } = null!;
    [Required] public string DisplayName { get; set; } = null!;
}

public class LoginRequest
{
    [Required] public string Username { get; set; } = null!;
    [Required] public string Password { get; set; } = null!;
}

public class ChangePasswordRequest
{
    [Required] public string CurrentPassword { get; set; } = null!;
    [Required] public string NewPassword { get; set; } = null!;
}

public class CreateGuildRequest
{
    [Required] public string GuildName { get; set; } = null!;
}

public class UpdateGuildRequest
{
    public string? GuildName { get; set; }
    public int? MaxMembers { get; set; }
}

public class ContributeRequest
{
    [Range(1, int.MaxValue)] public int Amount { get; set; }
}

public class TransferLeaderRequest
{
    [Required] public int TargetPlayerId { get; set; }
}

public class LoginResponse
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string Role { get; set; } = null!;
    public int Gold { get; set; }
}

public class PlayerDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public int Gold { get; set; }
    public string Role { get; set; } = null!;
    public string? GuildName { get; set; }
    public string? Rank { get; set; }
    public int? ContributedGold { get; set; }
}

public class GuildListItemDto
{
    public int GuildId { get; set; }
    public string GuildName { get; set; } = null!;
    public string LeaderName { get; set; } = null!;
    public int MemberCount { get; set; }
    public int MaxMembers { get; set; }
    public int Treasury { get; set; }
}

public class MemberDto
{
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public string DisplayName { get; set; } = null!;
    public string Rank { get; set; } = null!;
    public int ContributedGold { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class JoinRequestDto
{
    public int RequestId { get; set; }
    public int PlayerId { get; set; }
    public string Username { get; set; } = null!;
    public int GuildId { get; set; }
    public string GuildName { get; set; } = null!;
    public string Status { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime? HandledAt { get; set; }
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}

public class OkDto
{
    public string Message { get; set; } = "Thành công";
    public OkDto(string message) => Message = message;
}
