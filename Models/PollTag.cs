namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Связь опроса с тегом (многие-ко-многим)
/// </summary>
public partial class PollTag
{
    public int Id { get; set; }

    public int PollId { get; set; }

    public int TagId { get; set; }

    public virtual Poll Poll { get; set; } = null!;

    public virtual Tag Tag { get; set; } = null!;
}
