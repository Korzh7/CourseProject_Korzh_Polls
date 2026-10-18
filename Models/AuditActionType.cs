using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Справочник типов событий журнала аудита
/// </summary>
public partial class AuditActionType
{
    public int Id { get; set; }

    public string ActionName { get; set; } = null!;

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
