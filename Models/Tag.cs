using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Тег для классификации опросов
/// </summary>
public partial class Tag
{
    public int Id { get; set; }

    public string TagName { get; set; } = null!;

    public virtual ICollection<PollTag> PollTags { get; set; } = new List<PollTag>();
}
