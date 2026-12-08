using System.Security.Cryptography;
using System.Text;

// The special admin login: user "admin" with its password opens the admin panel (AdminPanel)
// instead of logging in to the server. It only changes the local game: it gives no rights on the
// server, and while it's on, scores don't go to the online ranking.
// Only the SHA-256 hash of the password is stored here, never the password itself.
public static class AdminMode
{
    const string User = "admin";
    const string PasswordHash = "41e5653fc7aeb894026d6bb7b2db7f65902b454945fa8fd65a6327047b5277fb";

    public static bool Active { get; private set; }

    // True (and admin mode turns on) if these are the admin's credentials.
    public static bool TryLogin(string user, string password)
    {
        if (user == null || password == null || user.Trim() != User || Hash(password) != PasswordHash) return false;
        Active = true;
        return true;
    }

    public static void Exit() => Active = false;

    static string Hash(string text)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
        var hex = new StringBuilder(bytes.Length * 2);
        foreach (var b in bytes) hex.Append(b.ToString("x2"));
        return hex.ToString();
    }
}
