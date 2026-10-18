using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Вопрос опроса
/// </summary>
public partial class Question
{
    public int Id { get; set; }

    public int PollId { get; set; }

    public int QuestionTypeId { get; set; }

    public string QuestionText { get; set; } = null!;

    public int OrderNumber { get; set; }

    public bool IsRequired { get; set; } = true;

    public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();

    public virtual Poll Poll { get; set; } = null!;

    public virtual QuestionType QuestionType { get; set; } = null!;

    public virtual ICollection<QuestionOption> QuestionOptions { get; set; } = new List<QuestionOption>();

    [NotMapped]
    public string Text
    {
        get => QuestionText;
        set => QuestionText = value;
    }

    [NotMapped]
    public string Type => QuestionType?.TypeName ?? string.Empty;
}
