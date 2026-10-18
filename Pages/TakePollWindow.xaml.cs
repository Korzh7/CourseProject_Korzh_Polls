using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.EntityFrameworkCore;
using UP01_Korzh_Polls.Models;

namespace UP01_Korzh_Polls.Pages;

/// <summary>
/// Окно прохождения опроса: отображение вопросов и сохранение ответов пользователя
/// </summary>
public partial class TakePollWindow : Window
{
    private readonly int _pollId;
    private readonly int _userId;
    private readonly List<(Question Question, List<ToggleButton> Toggles, TextBox? CustomText)> _questionBindings = new();

    public bool IsVoteSaved { get; private set; }

    public TakePollWindow(int pollId, int userId)
    {
        InitializeComponent();
        _pollId = pollId;
        _userId = userId;

        LoadPollData();
    }

    /// <summary>
    /// Загрузка опроса, его вопросов и вариантов ответов из базы данных
    /// </summary>
    private void LoadPollData()
    {
        try
        {
            using var db = new PollsDbContext();
            var poll = db.Polls
                .Include(p => p.Questions).ThenInclude(q => q.QuestionType)
                .Include(p => p.Questions).ThenInclude(q => q.QuestionOptions)
                .FirstOrDefault(p => p.Id == _pollId);

            if (poll == null)
            {
                MessageBox.Show("Опрос не найден в базе данных.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                Close();
                return;
            }

            TxtPollTitle.Text = poll.Title;
            TxtPollDescription.Text = string.IsNullOrWhiteSpace(poll.Description)
                ? "Пожалуйста, ответьте на вопросы ниже."
                : poll.Description;

            var questions = poll.Questions.OrderBy(q => q.OrderNumber).ToList();

            // Если в опросе нет явных вопросов, создаем один базовый вариант подтверждения
            if (!questions.Any())
            {
                var border = new Border
                {
                    Background = (System.Windows.Media.Brush)FindResource("SurfaceColor"),
                    BorderBrush = (System.Windows.Media.Brush)FindResource("BorderBrushColor"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 0, 12)
                };

                var sp = new StackPanel();
                sp.Children.Add(new TextBlock
                {
                    Text = "Подтверждение участия в опросе",
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    Margin = new Thickness(0, 0, 0, 10),
                    Foreground = (System.Windows.Media.Brush)FindResource("TextColor")
                });

                var rb = new RadioButton
                {
                    Content = "Я поддерживаю / согласен с условиями данного голосования",
                    IsChecked = true,
                    Margin = new Thickness(0, 4, 0, 4),
                    Foreground = (System.Windows.Media.Brush)FindResource("TextColor")
                };
                sp.Children.Add(rb);

                border.Child = sp;
                QuestionsContainer.Children.Add(border);
                return;
            }

            int questionIndex = 1;
            foreach (var q in questions)
            {
                var card = new Border
                {
                    Background = (System.Windows.Media.Brush)FindResource("SurfaceColor"),
                    BorderBrush = (System.Windows.Media.Brush)FindResource("BorderBrushColor"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(14),
                    Margin = new Thickness(0, 0, 0, 12)
                };

                var stack = new StackPanel();

                // Заголовок вопроса
                stack.Children.Add(new TextBlock
                {
                    Text = $"Вопрос {questionIndex++}: {q.Text}",
                    FontWeight = FontWeights.Bold,
                    FontSize = 14,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 0, 0, 10),
                    Foreground = (System.Windows.Media.Brush)FindResource("TextColor")
                });

                var toggleList = new List<ToggleButton>();
                string groupName = $"Question_{q.Id}";
                bool isMultiple = q.QuestionType?.AllowsMultiple == true;

                bool requiresOptions = q.QuestionType?.RequiresOptions ?? true;
                bool isScale = q.Type.Contains("Шкала оценки", StringComparison.OrdinalIgnoreCase);

                var options = q.QuestionOptions.OrderBy(o => o.OrderNumber).ToList();
                if (requiresOptions && options.Any())
                {
                    Panel optionsContainer = isScale
                        ? new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(5, 4, 0, 4) }
                        : stack;

                    foreach (var opt in options)
                    {
                        ToggleButton btn = isMultiple
                            ? new CheckBox
                            {
                                Content = opt.OptionText,
                                Tag = opt.Id,
                                Margin = isScale ? new Thickness(0, 0, 14, 0) : new Thickness(5, 4, 0, 4),
                                FontSize = 13,
                                Foreground = (System.Windows.Media.Brush)FindResource("TextColor")
                            }
                            : new RadioButton
                            {
                                Content = opt.OptionText,
                                GroupName = groupName,
                                Tag = opt.Id,
                                Margin = isScale ? new Thickness(0, 0, 14, 0) : new Thickness(5, 4, 0, 4),
                                FontSize = 13,
                                IsChecked = toggleList.Count == 0,
                                Foreground = (System.Windows.Media.Brush)FindResource("TextColor")
                            };

                        toggleList.Add(btn);
                        optionsContainer.Children.Add(btn);
                    }

                    if (isScale)
                    {
                        stack.Children.Add(optionsContainer);
                    }
                    _questionBindings.Add((q, toggleList, null));
                }
                else
                {
                    // Если у вопроса текстовый ответ
                    var tb = new TextBox
                    {
                        Height = 32,
                        Margin = new Thickness(0, 5, 0, 0),
                        Padding = new Thickness(6, 4, 6, 4)
                    };
                    stack.Children.Add(tb);
                    _questionBindings.Add((q, toggleList, tb));
                }

                card.Child = stack;
                QuestionsContainer.Children.Add(card);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки вопросов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Сохранение голоса и ответов пользователя в базу данных
    /// </summary>
    private void BtnSubmit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var db = new PollsDbContext();

            // Создаем запись об участии (Response)
            var response = new Response
            {
                PollId = _pollId,
                UserId = _userId,
                StartedAt = DateTime.Now,
                SubmittedAt = DateTime.Now
            };

            db.Responses.Add(response);
            db.SaveChanges(); // получаем response.Id

            // Сохраняем ответы на каждый вопрос (Answer)
            foreach (var item in _questionBindings)
            {
                if (item.Toggles.Any())
                {
                    foreach (var toggle in item.Toggles.Where(t => t.IsChecked == true))
                    {
                        if (toggle.Tag is int optId)
                        {
                            db.Answers.Add(new Answer
                            {
                                ResponseId = response.Id,
                                QuestionId = item.Question.Id,
                                OptionId = optId
                            });
                        }
                    }
                }
                else if (item.CustomText != null)
                {
                    var txt = item.CustomText.Text.Trim();
                    if (!string.IsNullOrWhiteSpace(txt))
                    {
                        db.Answers.Add(new Answer
                        {
                            ResponseId = response.Id,
                            QuestionId = item.Question.Id,
                            TextAnswer = txt
                        });
                    }
                }
            }

            db.SaveChanges();
            SecurityHelper.LogSecurityEvent(_userId, "ПРОХОЖДЕНИЕ_ОПРОСА", "response", response.Id, $"Пользователь проголосовал в опросе ID={_pollId}");

            IsVoteSaved = true;
            MessageBox.Show("Ваши ответы успешно сохранены и учтены в статистике!", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка сохранения ответов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Закрытие окна без сохранения
    /// </summary>
    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
