using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Опрос или голосование
/// </summary>
public partial class Poll
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int CategoryId { get; set; }

    public int StatusId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? EndDate { get; set; }

    public bool IsAnonymous { get; set; }

    public int? MaxResponses { get; set; }

    public virtual Category Category { get; set; } = null!;

    public virtual PollStatus StatusNavigation { get; set; } = null!;

    public virtual UserAccount User { get; set; } = null!;

    public virtual ICollection<Question> Questions { get; set; } = new List<Question>();

    public virtual ICollection<Response> Responses { get; set; } = new List<Response>();

    public virtual ICollection<PollTargetGroup> PollTargetGroups { get; set; } = new List<PollTargetGroup>();

    public virtual ICollection<PollTag> PollTags { get; set; } = new List<PollTag>();

    public virtual ICollection<PollComment> PollComments { get; set; } = new List<PollComment>();

    [NotMapped]
    public string Status => StatusNavigation?.StatusName ?? string.Empty;
}
