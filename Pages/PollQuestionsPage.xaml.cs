using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using UP01_Korzh_Polls.Models;

namespace UP01_Korzh_Polls.Pages;

/// <summary>
/// Конструктор вопросов и вариантов ответа для выбранного опроса
/// </summary>
public partial class PollQuestionsPage : Page
{
    private readonly int _pollId;

    public PollQuestionsPage(Poll poll)
    {
        InitializeComponent();
        _pollId = poll.Id;
        TxtPollHeader.Text = $"КОНСТРУКТОР ВОПРОСОВ: {poll.Title}";
        LoadQuestionTypes();
        LoadQuestions();
    }

    private void LoadQuestionTypes()
    {
        try
        {
            using var db = new PollsDbContext();
            var types = db.QuestionTypes.AsNoTracking().OrderBy(t => t.Id).ToList();
            CbQuestionType.ItemsSource = types;
            if (types.Any())
            {
                CbQuestionType.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки типов вопросов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadQuestions()
    {
        try
        {
            using var db = new PollsDbContext();
            var questions = db.Questions
                .Include(q => q.QuestionType)
                .Where(q => q.PollId == _pollId)
                .OrderBy(q => q.OrderNumber)
                .AsNoTracking()
                .ToList();

            DgQuestions.ItemsSource = questions;
            DgOptions.ItemsSource = null;
            TxtOptionsHeader.Text = "Варианты ответа (выберите вопрос)";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки вопросов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadOptions(int questionId, string questionText)
    {
        try
        {
            using var db = new PollsDbContext();
            var options = db.QuestionOptions
                .Where(o => o.QuestionId == questionId)
                .OrderBy(o => o.OrderNumber)
                .AsNoTracking()
                .ToList();

            DgOptions.ItemsSource = options;
            TxtOptionsHeader.Text = $"Варианты для: {questionText}";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки вариантов ответа: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DgQuestions_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DgQuestions.SelectedItem is Question selected)
        {
            LoadOptions(selected.Id, selected.QuestionText);
            bool canEditOptions = selected.QuestionType?.RequiresOptions != false
                && !selected.Type.Contains("Шкала оценки", StringComparison.OrdinalIgnoreCase);
            TbOptionText.IsEnabled = canEditOptions;
        }
    }

    private void BtnAddQuestion_Click(object sender, RoutedEventArgs e)
    {
        string text = TbQuestionText.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show("Введите текст вопроса!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (CbQuestionType.SelectedValue is not int typeId)
        {
            MessageBox.Show("Выберите тип вопроса!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new PollsDbContext();
            int nextOrder = (db.Questions.Where(q => q.PollId == _pollId).Max(q => (int?)q.OrderNumber) ?? 0) + 1;

            var q = new Question
            {
                PollId = _pollId,
                QuestionTypeId = typeId,
                QuestionText = text,
                OrderNumber = nextOrder,
                IsRequired = ChkRequired.IsChecked == true
            };

            db.Questions.Add(q);
            db.SaveChanges();

            var qType = db.QuestionTypes.AsNoTracking().FirstOrDefault(t => t.Id == typeId);
            if (qType != null && qType.TypeName.Contains("Шкала оценки", StringComparison.OrdinalIgnoreCase))
            {
                var scaleChoice = MessageBox.Show(
                    "Выберите размер шкалы оценки:\n\nДа — от 1 до 5\nНет — от 1 до 10",
                    "Настройка шкалы оценки", MessageBoxButton.YesNo, MessageBoxImage.Question);
                int maxScale = scaleChoice == MessageBoxResult.Yes ? 5 : 10;
                for (int i = 1; i <= maxScale; i++)
                {
                    db.QuestionOptions.Add(new QuestionOption
                    {
                        QuestionId = q.Id,
                        OptionText = i.ToString(),
                        OrderNumber = i
                    });
                }
                db.SaveChanges();
            }

            TbQuestionText.Clear();
            LoadQuestions();

            // Если вопрос требует вариантов ответа — сразу выделяем его и ставим фокус на ввод варианта
            var added = (DgQuestions.ItemsSource as System.Collections.Generic.IEnumerable<Question>)?.FirstOrDefault(x => x.Id == q.Id);
            if (added != null)
            {
                DgQuestions.SelectedItem = added;
                if (added.QuestionType?.RequiresOptions == true &&
                    !added.Type.Contains("Шкала оценки", StringComparison.OrdinalIgnoreCase))
                {
                    TbOptionText.Focus();
                }
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка добавления вопроса: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnDeleteQuestion_Click(object sender, RoutedEventArgs e)
    {
        if (DgQuestions.SelectedItem is not Question selected)
        {
            MessageBox.Show("Выберите вопрос для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Удалить вопрос «{selected.QuestionText}» и все его варианты?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        try
        {
            using var db = new PollsDbContext();
            var relatedAnswers = db.Answers.Where(a => a.QuestionId == selected.Id).ToList();
            if (relatedAnswers.Count > 0)
            {
                db.Answers.RemoveRange(relatedAnswers);
                db.SaveChanges();
            }

            var entity = db.Questions.FirstOrDefault(q => q.Id == selected.Id);
            if (entity != null)
            {
                db.Questions.Remove(entity);
                db.SaveChanges();
            }
            LoadQuestions();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления вопроса: {ex.Message}\n(Возможно, по этому вопросу уже есть ответы пользователей.)", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnAddOption_Click(object sender, RoutedEventArgs e)
    {
        if (DgQuestions.SelectedItem is not Question selectedQuestion)
        {
            MessageBox.Show("Сначала выберите вопрос слева!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (selectedQuestion.QuestionType?.RequiresOptions == false)
        {
            MessageBox.Show("Для вопроса типа «Текстовый ответ» варианты ответа добавлять нельзя — пользователь вводит текст свободно.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (selectedQuestion.Type.Contains("Шкала оценки", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("Для вопроса типа «Шкала оценки» варианты (1–5 или 1–10) формируются автоматически при создании вопроса.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string text = TbOptionText.Text.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show("Введите текст варианта ответа!", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new PollsDbContext();
            int nextOrder = (db.QuestionOptions.Where(o => o.QuestionId == selectedQuestion.Id).Max(o => (int?)o.OrderNumber) ?? 0) + 1;

            var opt = new QuestionOption
            {
                QuestionId = selectedQuestion.Id,
                OptionText = text,
                OrderNumber = nextOrder
            };

            db.QuestionOptions.Add(opt);
            db.SaveChanges();

            TbOptionText.Clear();
            LoadOptions(selectedQuestion.Id, selectedQuestion.QuestionText);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка добавления варианта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnDeleteOption_Click(object sender, RoutedEventArgs e)
    {
        if (DgQuestions.SelectedItem is not Question selectedQuestion || DgOptions.SelectedItem is not QuestionOption selectedOption)
        {
            MessageBox.Show("Выберите вариант ответа для удаления.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new PollsDbContext();
            var entity = db.QuestionOptions.FirstOrDefault(o => o.Id == selectedOption.Id);
            if (entity != null)
            {
                db.QuestionOptions.Remove(entity);
                db.SaveChanges();
            }
            LoadOptions(selectedQuestion.Id, selectedQuestion.QuestionText);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка удаления варианта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
