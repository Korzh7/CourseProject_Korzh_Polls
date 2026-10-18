using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Вспомогательный класс безопасности для криптографического хеширования паролей и аудита событий
/// </summary>
public static class SecurityHelper
{
    /// <summary>
    /// Вычисление SHA-256 хеша строки пароля с возвратом в шестнадцатеричном представлении
    /// </summary>
    /// <param name="password">Исходный пароль пользователя</param>
    /// <returns>Шестнадцатеричная строка хеша SHA-256</returns>
    public static string GetHash(string password)
    {
        if (string.IsNullOrEmpty(password)) return string.Empty;
        using var hash = SHA256.Create();
        return string.Concat(hash.ComputeHash(Encoding.UTF8.GetBytes(password)).Select(x => x.ToString("X2")));
    }

    /// <summary>
    /// Запись события безопасности в журнал аудита БД через хранимую процедуру sp_LogSecurityEvent
    /// </summary>
    public static void LogSecurityEvent(int? userId, string actionName, string? tableName = null, int? recordId = null, string? details = null)
    {
        try
        {
            using var db = new PollsDbContext();
            db.Database.ExecuteSqlInterpolated(
                $"EXEC dbo.sp_LogSecurityEvent @UserId={userId}, @ActionName={actionName}, @TableName={tableName}, @RecordId={recordId}, @Details={details}");
        }
        catch
        {
            // Ошибка аудита не должна прерывать основной сценарий пользователя
        }
    }
}
