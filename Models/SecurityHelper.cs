using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace UP01_Korzh_Polls.Models;

/// <summary>
/// Вспомогательный класс безопасности для криптографического хеширования паролей и аудита событий
/// </summary>
public static class SecurityHelper
{
    private static readonly Regex FullNameRegex = new(@"^[\p{L}\s\-]{2,255}$", RegexOptions.Compiled);
    private static readonly Regex PhoneRegex = new(@"^[+\d\s\-\(\)]{6,25}$", RegexOptions.Compiled);
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    /// <summary>
    /// Проверка корректности ФИО (без цифр и спецсимволов), телефона (без букв) и Email.
    /// Возвращает текст ошибки или null, если все поля корректны.
    /// </summary>
    public static string? ValidateUserFields(string fullName, string? email, string? phone)
    {
        if (string.IsNullOrWhiteSpace(fullName) || !FullNameRegex.IsMatch(fullName.Trim()))
            return "ФИО должно содержать только буквы, пробелы и дефис (без цифр и спецсимволов)!";

        if (!string.IsNullOrWhiteSpace(email) && !EmailRegex.IsMatch(email.Trim()))
            return "Некорректный формат электронной почты (Email)!";

        if (!string.IsNullOrWhiteSpace(phone))
        {
            string trimmedPhone = phone.Trim();
            int digitCount = trimmedPhone.Count(char.IsDigit);
            if (!PhoneRegex.IsMatch(trimmedPhone) || digitCount < 6)
                return "Телефон должен содержать только цифры и допустимые знаки (+, -, скобки, пробел), минимум 6 цифр!";
        }

        return null;
    }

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
