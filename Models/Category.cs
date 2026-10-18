using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Категория опросов
/// </summary>
public partial class Category
{
    public int Id { get; set; }

    public string CategoryName { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Poll> Polls { get; set; } = new List<Poll>();

    [NotMapped]
    public string Name
    {
        get => CategoryName;
        set => CategoryName = value;
    }
}
