using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Вариант ответа на вопрос
/// </summary>
public partial class QuestionOption
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    public string OptionText { get; set; } = null!;

    public int OrderNumber { get; set; } = 1;

    public virtual ICollection<Answer> Answers { get; set; } = new List<Answer>();

    public virtual Question Question { get; set; } = null!;

    [NotMapped]
    public string Text
    {
        get => OptionText;
        set => OptionText = value;
    }
}
