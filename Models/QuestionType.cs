using System.Collections.Generic;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Тип вопроса опроса (Одиночный выбор, Множественный выбор, Текстовый ответ, Шкала оценки)
/// </summary>
public partial class QuestionType
{
    public int Id { get; set; }

    public string TypeName { get; set; } = null!;

    public bool AllowsMultiple { get; set; }

    public bool RequiresOptions { get; set; }

    public virtual ICollection<Question> Questions { get; set; } = new List<Question>();
}
