using System;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Комментарий участника к опросу
/// </summary>
public partial class PollComment
{
    public int Id { get; set; }

    public int PollId { get; set; }

    public int UserId { get; set; }

    public string CommentText { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    public virtual Poll Poll { get; set; } = null!;

    public virtual UserAccount User { get; set; } = null!;
}
