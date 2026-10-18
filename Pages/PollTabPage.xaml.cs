using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;
using Microsoft.EntityFrameworkCore;
using UP01_Korzh_Polls.Models;

namespace UP01_Korzh_Polls.Pages;

/// <summary>
/// Страница управления опросами: просмотр списка, добавление, редактирование и каскадное удаление
/// </summary>
public partial class PollTabPage : Page
{
    private List<Poll> _allPolls = new();

    /// <summary>
    /// Конструктор страницы управления опросами
    /// </summary>
    public PollTabPage()
    {
        InitializeComponent();
        LoadFilters();
        LoadData();
        this.IsVisibleChanged += Page_IsVisibleChanged;
    }

    private void LoadFilters()
    {
        try
        {
            using var db = new PollsDbContext();
            var categories = new List<string> { "Все категории" };
            categories.AddRange(db.Categories.AsNoTracking().OrderBy(c => c.CategoryName).Select(c => c.CategoryName));
            CbFilterCategory.ItemsSource = categories;
            CbFilterCategory.SelectedIndex = 0;

            var statuses = new List<string> { "Все статусы" };
            statuses.AddRange(db.PollStatuses.AsNoTracking().OrderBy(s => s.Id).Select(s => s.StatusName));
            CbFilterStatus.ItemsSource = statuses;
            CbFilterStatus.SelectedIndex = 0;
        }
        catch
        {
        }
    }

    /// <summary>
    /// Загрузка опросов из базы данных с включением связанных данных пользователя и категории
    /// </summary>
    private void LoadData()
    {
        try
        {
            using var db = new PollsDbContext();
            _allPolls = db.Polls
                .Include(p => p.User)
                .Include(p => p.Category)
                .Include(p => p.StatusNavigation)
                .AsNoTracking()
                .ToList();
            ApplyPollFilters();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при загрузке опросов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ApplyPollFilters()
    {
        if (!IsInitialized) return;

        IEnumerable<Poll> query = _allPolls;

        string search = TbSearchPoll.Text?.Trim().ToLower() ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                p.Title.ToLower().Contains(search) ||
                (p.User?.FullName.ToLower().Contains(search) ?? false));
        }

        if (CbFilterCategory.SelectedItem is string cat && cat != "Все категории")
        {
            query = query.Where(p => p.Category?.CategoryName == cat);
        }

        if (CbFilterStatus.SelectedItem is string st && st != "Все статусы")
        {
            query = query.Where(p => p.Status == st);
        }

        query = CbSortPoll.SelectedIndex switch
        {
            1 => query.OrderBy(p => p.CreatedAt),
            2 => query.OrderBy(p => p.Title),
            _ => query.OrderByDescending(p => p.CreatedAt)
        };

        DataGridPoll.ItemsSource = query.ToList();
    }

    private void PollFilter_Changed(object sender, EventArgs e)
    {
        ApplyPollFilters();
    }

    private void BtnResetPollFilter_Click(object sender, RoutedEventArgs e)
    {
        TbSearchPoll.Clear();
        CbFilterCategory.SelectedIndex = 0;
        CbFilterStatus.SelectedIndex = 0;
        CbSortPoll.SelectedIndex = 0;
        ApplyPollFilters();
    }

    /// <summary>
    /// Автоматическое обновление таблицы опросов при возврате на страницу
    /// </summary>
    /// <param name="sender">Текущая страница</param>
    /// <param name="e">Параметры изменения свойства видимости</param>
    private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (Visibility == Visibility.Visible)
        {
            LoadData();
        }
    }

    /// <summary>
    /// Переход на форму добавления нового опроса
    /// </summary>
    /// <param name="sender">Кнопка «Добавить»</param>
    /// <param name="e">Параметры события клика</param>
    private void ButtonAdd_Click(object sender, RoutedEventArgs e)
    {
        NavigationService?.Navigate(new AddPollPage(null));
    }

    /// <summary>
    /// Каскадное удаление выбранных опросов, а также всех связанных с ними вопросов, вариантов и ответов
    /// </summary>
    /// <param name="sender">Кнопка «Удалить»</param>
    /// <param name="e">Параметры события клика</param>
    private void ButtonDel_Click(object sender, RoutedEventArgs e)
    {
        var pollsForRemoving = DataGridPoll.SelectedItems.Cast<Poll>().ToList();

        if (!pollsForRemoving.Any())
        {
            MessageBox.Show("Выберите хотя бы один опрос для удаления!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (MessageBox.Show($"Вы точно хотите удалить записи в количестве {pollsForRemoving.Count} элементов? Связанные вопросы и голоса будут удалены каскадно!",
            "Внимание", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
        {
            try
            {
                using var db = new PollsDbContext();
                var ids = pollsForRemoving.Select(p => p.Id).ToList();
                var responsesToDelete = db.Responses.Where(r => ids.Contains(r.PollId)).ToList();
                if (responsesToDelete.Count > 0)
                {
                    db.Responses.RemoveRange(responsesToDelete);
                    db.SaveChanges();
                }

                var itemsToDelete = db.Polls.Where(p => ids.Contains(p.Id)).ToList();

                db.Polls.RemoveRange(itemsToDelete);
                db.SaveChanges();

                MessageBox.Show("Данные успешно удалены!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// Переход на форму редактирования выбранного опроса
    /// </summary>
    /// <param name="sender">Кнопка редактирования строки опроса</param>
    /// <param name="e">Параметры события клика</param>
    private void ButtonEdit_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is Poll poll)
        {
            NavigationService?.Navigate(new AddPollPage(poll));
        }
    }

    /// <summary>
    /// Переход к конструктору вопросов и вариантов ответа выбранного опроса
    /// </summary>
    private void ButtonQuestions_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as Button)?.DataContext is Poll poll)
        {
            NavigationService?.Navigate(new PollQuestionsPage(poll));
        }
    }
}
