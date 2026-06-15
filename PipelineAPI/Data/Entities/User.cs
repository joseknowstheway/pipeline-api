namespace PipelineAPI.Data.Entities;

/// <summary>
/// An application user. Owns a private set of contacts. The password is never
/// stored in plaintext — only the bcrypt hash lives here.
/// </summary>
public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation: every contact this user owns.
    public List<Contact> Contacts { get; set; } = new();
}
