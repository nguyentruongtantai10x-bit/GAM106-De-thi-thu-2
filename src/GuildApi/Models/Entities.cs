using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GuildApi.Models;

public static class Roles
{
    public const string Player = "Player";
    public const string Admin = "Admin";
}

public static class Ranks
{
    public const string Leader = "Leader";
    public const string Officer = "Officer";
    public const string Member = "Member";

    public static int Level(string rank) => rank switch
    {
        Leader => 3,
        Officer => 2,
        Member => 1,
        _ => 0
    };
}

public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string Accepted = "Accepted";
    public const string Rejected = "Rejected";
    public const string Cancelled = "Cancelled";
}

[Table("Player")]
public class Player
{
    [Key]
    [Column("PlayerId")]
    public int PlayerId { get; set; }

    [Column("Username", TypeName = "varchar(20)")]
    public string Username { get; set; } = null!;

    [Column("DisplayName", TypeName = "varchar(50)")]
    public string DisplayName { get; set; } = null!;

    [Column("PasswordHash", TypeName = "varchar(255)")]
    public string PasswordHash { get; set; } = null!;

    [Column("Gold")]
    public int Gold { get; set; }

    [Column("Role", TypeName = "varchar(10)")]
    public string Role { get; set; } = Roles.Player;

    [Column("IsLocked")]
    public bool IsLocked { get; set; }

    public GuildMember? GuildMember { get; set; }
}

[Table("Guild")]
public class Guild
{
    [Key]
    [Column("GuildId")]
    public int GuildId { get; set; }

    [Column("GuildName", TypeName = "varchar(50)")]
    public string GuildName { get; set; } = null!;

    [Column("MaxMembers")]
    public int MaxMembers { get; set; } = 10;

    [Column("Treasury")]
    public int Treasury { get; set; }

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    public List<GuildMember> Members { get; set; } = new();
    public List<JoinRequest> Requests { get; set; } = new();
}

[Table("GuildMember")]
public class GuildMember
{
    [Key]
    [Column("PlayerId")]
    public int PlayerId { get; set; }

    [Column("GuildId")]
    public int GuildId { get; set; }

    [Column("Rank", TypeName = "varchar(10)")]
    public string Rank { get; set; } = Ranks.Member;

    [Column("ContributedGold")]
    public int ContributedGold { get; set; }

    [Column("JoinedAt")]
    public DateTime JoinedAt { get; set; }

    public Player Player { get; set; } = null!;
    public Guild Guild { get; set; } = null!;
}

[Table("JoinRequest")]
public class JoinRequest
{
    [Key]
    [Column("RequestId")]
    public int RequestId { get; set; }

    [Column("PlayerId")]
    public int PlayerId { get; set; }

    [Column("GuildId")]
    public int GuildId { get; set; }

    [Column("Status", TypeName = "varchar(10)")]
    public string Status { get; set; } = RequestStatuses.Pending;

    [Column("CreatedAt")]
    public DateTime CreatedAt { get; set; }

    [Column("HandledAt", TypeName = "datetime")]
    public DateTime? HandledAt { get; set; }

    public Player Player { get; set; } = null!;
    public Guild Guild { get; set; } = null!;
}
