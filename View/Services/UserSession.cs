
using Model;

namespace View.Services;

public class UserSession(System.Net.CookieContainer cookies)
{
    public int UserId { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    public string ProfileImageUrl { get; private set; } = "";
    public string Initial => Username.Length == 0 ? "?" : Username[..1].ToUpperInvariant();

    public void SetProfileImage(byte[] image)
    {
        ProfileImageUrl = ProfileImage.DataUrl(image);
        OnChange?.Invoke();
    }

    public bool IsLoggedIn => UserId > 0;

    public event Action? OnChange;

    public void Login(User user)
    {
        ProfileImageUrl = "";
        UserId = user.Id;
        Username = user.Username;
        FullName = user.FullName;
        Email = user.Email;
        Role = user.Role;

        if (OnChange != null)
        {
            OnChange.Invoke();
        }
    }

    public void Logout()
    {
        ProfileImageUrl = "";
        foreach (System.Net.Cookie cookie in cookies.GetAllCookies()) cookie.Expired = true;
        UserId = 0;
        Username = string.Empty;
        FullName = string.Empty;
        Email = string.Empty;
        Role = default;

        if (OnChange != null)
        {
            OnChange.Invoke();
        }
    }
}
