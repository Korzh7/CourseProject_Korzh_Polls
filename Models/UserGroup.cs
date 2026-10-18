using System;
using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Учебная или рабочая группа пользователей
/// </summary>
public partial class UserGroup
{
    public int Id { get; set; }

    public string GroupName { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<UserAccount> UserAccounts { get; set; } = new List<UserAccount>();

    public virtual ICollection<PollTargetGroup> PollTargetGroups { get; set; } = new List<PollTargetGroup>();
}
