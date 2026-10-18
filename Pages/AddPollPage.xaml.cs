using System;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;
using UP01_Korzh_Polls.Models;

namespace UP01_Korzh_Polls.Pages;

/// <summary>
/// Форма создания нового опроса или редактирования параметров существующего опроса
/// </summary>
public partial class AddPollPage : Page
{
    private Poll _currentPoll = new Poll();

    /// <summary>
    /// Конструктор формы добавления/редактирования опроса: загрузка списков авторов и категорий
    /// </summary>
    /// <param name="selectedPoll">Выбранный опрос для редактирования или null для нового</param>
    public AddPollPage(Poll? selectedPoll)
    {
        InitializeComponent();

        try
        {
            using var db = new PollsDbContext();
            CBUser.ItemsSource = db.UserAccounts.AsNoTracking().ToList();
            CBCategory.ItemsSource = db.Categories.AsNoTracking().ToList();
            CBStatus.ItemsSource = db.PollStatuses.AsNoTracking().OrderBy(s => s.Id).Select(s => s.StatusName).ToList();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки списков: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }

        if (selectedPoll != null)
        {
            _currentPoll = selectedPoll;
            HeaderTextBlock.Text = "РЕДАКТИРОВАНИЕ ОПРОСА";
            CBStatus.SelectedItem = _currentPoll.Status;
        }
        else
        {
            _currentPoll.CreatedAt = DateTime.Now;
            CBStatus.SelectedItem = "Активен";
        }

        DataContext = _currentPoll;
    }

    /// <summary>
    /// Проверка заполнения полей опроса и сохранение изменений в базе данных
    /// </summary>
    /// <param name="sender">Кнопка «Сохранить»</param>
    /// <param name="e">Параметры события клика</param>
    private void ButtonSave_Click(object sender, RoutedEventArgs e)
    {
        _currentPoll.Title = TBPollTitle.Text?.Trim() ?? string.Empty;
        _currentPoll.Description = string.IsNullOrWhiteSpace(TBPollDesc.Text) ? null : TBPollDesc.Text.Trim();

        var errors = new StringBuilder();

        if (string.IsNullOrWhiteSpace(_currentPoll.Title))
            errors.AppendLine("Укажите название опроса!");

        if (CBUser.SelectedValue == null)
            errors.AppendLine("Укажите автора опроса!");

        if (CBCategory.SelectedValue == null)
            errors.AppendLine("Укажите категорию опроса!");

        if (errors.Length > 0)
        {
            MessageBox.Show(errors.ToString(), "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new PollsDbContext();

            _currentPoll.UserId = CBUser.SelectedValue is int uid ? uid : 1;
            _currentPoll.CategoryId = CBCategory.SelectedValue is int cid ? cid : 1;
            string statusName = CBStatus.SelectedItem?.ToString() ?? "Активен";
            if (statusName == "Активен")
            {
                if (_currentPoll.Id == 0)
                {
                    MessageBox.Show(
                        "Нельзя сразу сделать активным новый опрос без вопросов.\nСохраните его со статусом «Черновик», добавьте вопросы (кнопка «Вопросы») и затем переведите в статус «Активен».",
                        "Проверка полноты опроса", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var pollQuestions = db.Questions
                    .Include(q => q.QuestionType)
                    .Include(q => q.QuestionOptions)
                    .Where(q => q.PollId == _currentPoll.Id)
                    .AsNoTracking()
                    .ToList();

                if (pollQuestions.Count == 0)
                {
                    MessageBox.Show(
                        "Нельзя активировать опрос без единого вопроса! Добавьте вопросы через кнопку «Вопросы» или сохраните как «Черновик».",
                        "Проверка полноты опроса", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var incomplete = pollQuestions.FirstOrDefault(q => q.QuestionType.RequiresOptions && q.QuestionOptions.Count < 2);
                if (incomplete != null)
                {
                    MessageBox.Show(
                        $"Вопрос «{incomplete.QuestionText}» требует выбора вариантов, но содержит менее 2 вариантов ответа.\nДобавьте варианты ответа в конструкторе вопросов или выберите тип «Текстовый ответ».",
                        "Проверка полноты опроса", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            int statusId = db.PollStatuses.FirstOrDefault(s => s.StatusName == statusName)?.Id ?? 2;
            _currentPoll.StatusId = statusId;
            _currentPoll.IsAnonymous = ChbAnonymous.IsChecked == true;

            if (_currentPoll.Id == 0)
            {
                _currentPoll.CreatedAt = DateTime.Now;
                db.Polls.Add(_currentPoll);
            }
            else
            {
                var existing = db.Polls.FirstOrDefault(p => p.Id == _currentPoll.Id);
                if (existing != null)
                {
                    existing.Title = _currentPoll.Title;
                    existing.Description = _currentPoll.Description;
                    existing.UserId = _currentPoll.UserId;
                    existing.CategoryId = _currentPoll.CategoryId;
                    existing.StatusId = statusId;
                    existing.IsAnonymous = _currentPoll.IsAnonymous;
                }
            }

            db.SaveChanges();
            MessageBox.Show("Данные успешно сохранены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            NavigationService?.GoBack();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Сброс значений всех полей формы создания опроса
    /// </summary>
    /// <param name="sender">Кнопка «Очистить»</param>
    /// <param name="e">Параметры события клика</param>
    private void ButtonClean_Click(object sender, RoutedEventArgs e)
    {
        TBPollTitle.Text = string.Empty;
        TBPollDesc.Text = string.Empty;
        if (CBUser.Items.Count > 0) CBUser.SelectedIndex = -1;
        if (CBCategory.Items.Count > 0) CBCategory.SelectedIndex = -1;
        CBStatus.SelectedIndex = 0;
        ChbAnonymous.IsChecked = false;

        _currentPoll.Title = string.Empty;
        _currentPoll.Description = string.Empty;
    }
}
