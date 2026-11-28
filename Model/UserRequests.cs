
using System.ComponentModel.DataAnnotations;

namespace Model;

// הנתונים הנדרשים ליצירת משתמש חדש במערכת.
public class CreateUserRequest
{
    // nullable מאפשר למחלקה המשותפת להחזיר את כל השגיאות גם כששדה חסר ב-JSON.
    public string? Username { get; set; } = "";
    public string? FullName { get; set; } = "";
    public string? Email { get; set; } = "";
    public string? Password { get; set; } = "";
}

// הנתונים שהמשתמש שולח בעת התחברות.
public class LoginRequest
{
    [Required]
    [StringLength(254)]
    public string Username { get; set; } = "";

    [Required]
    [StringLength(128)]
    public string Password { get; set; } = "";
}

// הנתונים הנדרשים לשינוי כתובת הדוא"ל.
public class UpdateEmailRequest
{
    public string? Email { get; set; } = "";
}

// גם סיסמה חדשה בעדכון נבדקת באותם כללים.
public class UpdatePasswordRequest
{
    public string? Password { get; set; } = "";
}

// הנתונים הנדרשים לשינוי תפקיד המשתמש.
public class UpdateRoleRequest
{
    [EnumDataType(typeof(UserRole))]
    public UserRole Role { get; set; }
}

// הנתונים הנדרשים להפעלה או להשבתה של משתמש.
public class UpdateActiveRequest
{
    public bool IsActive { get; set; }
}

// מחלקה לשמירת מספר המשתמשים בכל תפקיד.
public record RoleCount(string RoleName, int Count);
