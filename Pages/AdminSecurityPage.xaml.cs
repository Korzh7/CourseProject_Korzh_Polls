using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UP01_Korzh_Polls.Models;

namespace UP01_Korzh_Polls.Pages;

/// <summary>
/// Страница отчётности за период, журнала аудита безопасности и администрирования БД
/// </summary>
public partial class AdminSecurityPage : Page
{
    private readonly UserAccount? _adminUser;

    public class PeriodReportRow
    {
        public int PollId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public string AuthorName { get; set; } = string.Empty;
        public string StatusName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int ResponsesInPeriod { get; set; }
        public int AnswersInPeriod { get; set; }
    }

    public class AuditOverviewRow
    {
        public int AuditId { get; set; }
        public DateTime CreatedAt { get; set; }
        public string UserLogin { get; set; } = string.Empty;
        public string UserFullName { get; set; } = string.Empty;
        public string ActionName { get; set; } = string.Empty;
        public string? TableName { get; set; }
        public int? RecordId { get; set; }
        public string? Details { get; set; }
    }

    public class UserActivityRow
    {
        public int UserId { get; set; }
        public string Login { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public int PollsCreated { get; set; }
        public int PollsParticipated { get; set; }
        public int CommentsCount { get; set; }
    }

    public AdminSecurityPage(UserAccount? adminUser)
    {
        InitializeComponent();
        _adminUser = adminUser;

        DpFrom.SelectedDate = new DateTime(DateTime.Now.Year, 1, 1);
        DpTo.SelectedDate = DateTime.Now.Date.AddDays(1);

        LoadPeriodReport();
        LoadAuditFilter();
        LoadAuditLog();
        LoadUserActivity();
    }

    private void LoadPeriodReport()
    {
        try
        {
            DateTime from = DpFrom.SelectedDate ?? new DateTime(2026, 1, 1);
            DateTime to = (DpTo.SelectedDate ?? DateTime.Now).Date.AddDays(1).AddSeconds(-1);

            var rows = new List<PeriodReportRow>();
            using var conn = new SqlConnection(PollsDbContext.GetConnectionString());
            conn.Open();
            using var cmd = new SqlCommand("dbo.sp_GetPollsReportByPeriod", conn);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("@DateFrom", from);
            cmd.Parameters.AddWithValue("@DateTo", to);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new PeriodReportRow
                {
                    PollId = reader.GetInt32(0),
                    Title = reader.GetString(1),
                    CategoryName = reader.GetString(2),
                    AuthorName = reader.GetString(3),
                    StatusName = reader.GetString(4),
                    CreatedAt = reader.GetDateTime(5),
                    ResponsesInPeriod = reader.GetInt32(6),
                    AnswersInPeriod = reader.GetInt32(7)
                });
            }

            DgPeriodReport.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка формирования отчёта: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadAuditFilter()
    {
        try
        {
            using var db = new PollsDbContext();
            var actions = new List<string> { "Все события" };
            actions.AddRange(db.AuditActionTypes.AsNoTracking().OrderBy(a => a.ActionName).Select(a => a.ActionName));
            CbAuditAction.ItemsSource = actions;
            CbAuditAction.SelectedIndex = 0;
        }
        catch
        {
        }
    }

    private void LoadAuditLog()
    {
        try
        {
            string? selectedAction = CbAuditAction.SelectedItem as string;
            bool filterByAction = !string.IsNullOrWhiteSpace(selectedAction) && selectedAction != "Все события";

            var rows = new List<AuditOverviewRow>();
            using var conn = new SqlConnection(PollsDbContext.GetConnectionString());
            conn.Open();

            string sql = filterByAction
                ? "SELECT TOP 200 AuditId, CreatedAt, UserLogin, UserFullName, ActionName, TableName, RecordId, Details FROM dbo.vw_AuditSecurityOverview WHERE ActionName = @Action ORDER BY CreatedAt DESC"
                : "SELECT TOP 200 AuditId, CreatedAt, UserLogin, UserFullName, ActionName, TableName, RecordId, Details FROM dbo.vw_AuditSecurityOverview ORDER BY CreatedAt DESC";

            using var cmd = new SqlCommand(sql, conn);
            if (filterByAction)
                cmd.Parameters.AddWithValue("@Action", selectedAction!);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new AuditOverviewRow
                {
                    AuditId = reader.GetInt32(0),
                    CreatedAt = reader.GetDateTime(1),
                    UserLogin = reader.GetString(2),
                    UserFullName = reader.GetString(3),
                    ActionName = reader.GetString(4),
                    TableName = reader.IsDBNull(5) ? null : reader.GetString(5),
                    RecordId = reader.IsDBNull(6) ? null : reader.GetInt32(6),
                    Details = reader.IsDBNull(7) ? null : reader.GetString(7)
                });
            }

            DgAuditLog.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки журнала аудита: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void LoadUserActivity()
    {
        try
        {
            var rows = new List<UserActivityRow>();
            using var conn = new SqlConnection(PollsDbContext.GetConnectionString());
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT UserId, Login, FullName, RoleName, GroupName, PollsCreated, PollsParticipated, CommentsCount FROM dbo.vw_UserActivity ORDER BY PollsParticipated DESC, FullName",
                conn);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new UserActivityRow
                {
                    UserId = reader.GetInt32(0),
                    Login = reader.GetString(1),
                    FullName = reader.GetString(2),
                    RoleName = reader.GetString(3),
                    GroupName = reader.GetString(4),
                    PollsCreated = reader.GetInt32(5),
                    PollsParticipated = reader.GetInt32(6),
                    CommentsCount = reader.GetInt32(7)
                });
            }

            DgUserActivity.ItemsSource = rows;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки статистики пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnLoadReport_Click(object sender, RoutedEventArgs e)
    {
        LoadPeriodReport();
    }

    private void BtnRefreshAudit_Click(object sender, RoutedEventArgs e)
    {
        LoadAuditLog();
    }

    private void CbAuditAction_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (IsInitialized)
        {
            LoadAuditLog();
        }
    }

    private void BtnCloseExpired_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var db = new PollsDbContext();
            int affected = db.Database.ExecuteSqlRaw("EXEC dbo.sp_CloseExpiredPolls");
            MessageBox.Show("Процедура закрытия просроченных опросов выполнена успешно.", "Администрирование БД", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadPeriodReport();
            LoadAuditLog();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка выполнения процедуры: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void BtnBackupDb_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using var conn = new SqlConnection(PollsDbContext.GetConnectionString());
            conn.Open();

            using var pathCmd = new SqlCommand("SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(500))", conn);
            string? defaultBackupDir = pathCmd.ExecuteScalar() as string;
            if (string.IsNullOrWhiteSpace(defaultBackupDir))
                defaultBackupDir = Path.GetTempPath();

            string fileName = $"DB_Korzh_Polls_{DateTime.Now:yyyyMMdd_HHmmss}.bak";
            string fullPath = Path.Combine(defaultBackupDir, fileName);

            using var backupCmd = new SqlCommand("BACKUP DATABASE [DB_Korzh_Polls] TO DISK = @BackupPath WITH FORMAT, INIT, NAME = N'DB_Korzh_Polls Full Backup'", conn);
            backupCmd.Parameters.AddWithValue("@BackupPath", fullPath);
            backupCmd.ExecuteNonQuery();

            SecurityHelper.LogSecurityEvent(_adminUser?.Id, "РЕЗЕРВНОЕ_КОПИРОВАНИЕ", "DB_Korzh_Polls", null, $"Создана резервная копия: {fullPath}");
            MessageBox.Show($"Резервная копия базы данных успешно создана:\n{fullPath}", "Резервное копирование", MessageBoxButton.OK, MessageBoxImage.Information);
            LoadAuditLog();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка создания резервной копии: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
