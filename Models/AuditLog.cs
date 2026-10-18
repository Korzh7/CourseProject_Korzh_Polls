using System;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Запись журнала аудита безопасности и действий в системе
/// </summary>
public partial class AuditLog
{
    public int Id { get; set; }

    public int? UserId { get; set; }

    public int ActionTypeId { get; set; }

    public string? TableName { get; set; }

    public int? RecordId { get; set; }

    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual AuditActionType ActionType { get; set; } = null!;

    public virtual UserAccount? User { get; set; }
}
