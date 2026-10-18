namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Целевая группа опроса (многие-ко-многим)
/// </summary>
public partial class PollTargetGroup
{
    public int Id { get; set; }

    public int PollId { get; set; }

    public int GroupId { get; set; }

    public virtual Poll Poll { get; set; } = null!;

    public virtual UserGroup Group { get; set; } = null!;
}
