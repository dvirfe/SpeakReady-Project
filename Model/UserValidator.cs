using System.Net.Mail;
using System.Text;

namespace Model;

// כללי תקינות משותפים לתצוגה ול-API. בדיקת כפילויות נשארת ב-DAL.
public static class UserValidator
{
    public const int UsernameMinLength = 3;
    public const int UsernameMaxLength = 20;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;
    public const int EmailMaxLength = 254;
    public const int FullNameMaxLength = 100;

    public static string ValidateUsername(string? username)
    {
        if (string.IsNullOrWhiteSpace(username)) return "יש להקליד שם משתמש.";
        string value = username.Trim();
        if (value.Length < UsernameMinLength || value.Length > UsernameMaxLength)
            return $"שם המשתמש צריך להכיל בין {UsernameMinLength} ל-{UsernameMaxLength} תווים.";
        foreach (char c in value)
        {
            bool isEnglishLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
            bool isDigit = c >= '0' && c <= '9';
            if (!isEnglishLetter && !isDigit && c != '_')
                return "שם המשתמש יכול להכיל רק אותיות באנגלית, ספרות וקו תחתון.";
        }
        return "";
    }

    public static string ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return "יש להקליד אימייל.";
        string value = email.Trim();
        if (value.Length > EmailMaxLength || !MailAddress.TryCreate(value, out var address)
            || address.Address != value || value.IndexOf('.', value.IndexOf('@')) == -1)
            return "כתובת האימייל לא תקינה.";
        return "";
    }

    public static string ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password)) return "יש להקליד סיסמה.";
        if (password.Length < PasswordMinLength)
            return $"הסיסמה צריכה להכיל לפחות {PasswordMinLength} תווים.";
        // שומרים את מגבלת השדה ומונעים חריגה ממגבלת הקלט של BCrypt.
        if (password.Length > PasswordMaxLength || Encoding.UTF8.GetByteCount(password) > 72)
            return "הסיסמה ארוכה מדי. יש להשתמש בעד 72 בתים בקידוד UTF-8.";
        bool hasLetter = false, hasDigit = false;
        foreach (char c in password)
        {
            if (char.IsLetter(c)) hasLetter = true;
            if (char.IsDigit(c)) hasDigit = true;
        }
        return hasLetter && hasDigit ? "" : "הסיסמה צריכה להכיל לפחות אות אחת וספרה אחת.";
    }

    public static string ValidateFullName(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "יש להקליד שם מלא.";
        return fullName.Trim().Length <= FullNameMaxLength ? "" : $"השם המלא יכול להכיל עד {FullNameMaxLength} תווים.";
    }

    // ב-SpeakReady הסיסמה החדשה מתקבלת ב-DTO, ולא בשדה PasswordHash של User.
    public static List<string> Validate(CreateUserRequest request)
    {
        var errors = new List<string>();
        foreach (string error in new[] { ValidateUsername(request.Username), ValidateEmail(request.Email),
            ValidatePassword(request.Password), ValidateFullName(request.FullName) })
            if (error != "") errors.Add(error);
        return errors;
    }
}
