using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Роль пользователя в системе (Admin, Moderator, User)
/// </summary>
public partial class Role
{
    public int Id { get; set; }

    public string RoleName { get; set; } = null!;

    public virtual ICollection<UserAccount> UserAccounts { get; set; } = new List<UserAccount>();
}
