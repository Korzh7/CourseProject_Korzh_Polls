using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Статус опроса (Черновик, Активен, Завершен, Архив)
/// </summary>
public partial class PollStatus
{
    public int Id { get; set; }

    public string StatusName { get; set; } = null!;

    public virtual ICollection<Poll> Polls { get; set; } = new List<Poll>();
}
