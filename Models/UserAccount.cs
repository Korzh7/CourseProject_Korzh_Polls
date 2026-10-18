using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Учетная запись пользователя системы
/// </summary>
public partial class UserAccount
{
    public int Id { get; set; }

    public string Login { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public int RoleId { get; set; }

    public int? GroupId { get; set; }

    public string FullName { get; set; } = null!;

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? Photo { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public virtual Role RoleNavigation { get; set; } = null!;

    public virtual UserGroup? Group { get; set; }

    public virtual ICollection<Poll> Polls { get; set; } = new List<Poll>();

    public virtual ICollection<Response> Responses { get; set; } = new List<Response>();

    public virtual ICollection<PollComment> PollComments { get; set; } = new List<PollComment>();

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    /// <summary>
    /// Отображаемое название роли пользователя (для привязки в UI)
    /// </summary>
    [NotMapped]
    public string Role => RoleNavigation?.RoleName ?? string.Empty;

    /// <summary>
    /// Отображаемое название группы пользователя (для привязки в UI)
    /// </summary>
    [NotMapped]
    public string GroupName => Group?.GroupName ?? "Без группы";
}
